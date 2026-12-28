#!/usr/bin/env bash
# Builds the release APK and publishes it, with its landing page, to the public R2 bucket.
#
#   deploy/publish-apk.sh             build, upload, verify
#   deploy/publish-apk.sh --dry-run   build the APK and the page, upload nothing
#   deploy/publish-apk.sh --page-only rebuild and upload the page only; the APK already built must be the public one
#
# Sign in once with `npx wrangler login` (in your browser). No token or key belongs in this file.
# The APK is signed with the release key (see Core.Mobile/android/app/build.gradle.kts). For a tagged release use
# deploy/deploy-latest.sh: it also sets the version, and phones refuse an APK older than the installed one.
set -euo pipefail

API_BASE_URL=https://gymhive-uat.yasserbr.dev
BUCKET=gymhive-downloads
PUBLIC=https://downloads.yasserbr.dev
APK_TYPE=application/vnd.android.package-archive

export WRANGLER_HIDE_BANNER=true WRANGLER_SEND_METRICS=false
# Run outside the repository: wrangler leaves a .wrangler cache folder where it runs. File paths are absolute.
wrangler() { (cd "${TMPDIR:-/tmp}" && npx --yes wrangler@4 "$@"); }
say() { printf '\n== %s\n' "$*"; }
die() { printf 'STOPPED: %s\n' "$*" >&2; exit 1; }

dry_run=false
page_only=false
for arg in "$@"; do
  case "$arg" in
    --dry-run) dry_run=true ;;
    --page-only) page_only=true ;;
    *) die "unknown argument: $arg" ;;
  esac
done

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
fvm=$(command -v fvm || echo "$HOME/.pub-cache/bin/fvm")
[ -x "$fvm" ] || die "fvm not found"

if [ "$dry_run" = false ]; then
  who=$(wrangler whoami 2>&1) || die "wrangler whoami failed"
  case "$who" in *"not authenticated"*) die "not signed in: run  npx wrangler login" ;; esac
fi

# The contact buttons on the page. No phone number or address belongs in Git: they come from the environment
# or from a file on this computer.
contact=${CONTACT_FILE:-$HOME/secrets/gymhive/contact.env}
if [ -f "$contact" ]; then . "$contact"; fi
[ -n "${CONTACT_WHATSAPP:-}" ] && [ -n "${CONTACT_EMAIL:-}" ] || die "set CONTACT_WHATSAPP and CONTACT_EMAIL, or put them in $contact"

apk=$root/Core.Mobile/build/app/outputs/flutter-apk/app-release.apk
if [ "$page_only" = false ]; then
  # Android's release lint needs JDK 21 or newer; the build still targets Java 17.
  jdk=${APK_JAVA_HOME:-$(ls -d "$HOME"/development/jdk-2[1-9]* 2>/dev/null | tail -n 1 || true)}
  [ -x "$jdk/bin/java" ] || die "no JDK 21+ found; set APK_JAVA_HOME"

  signing=${GYMHIVE_SIGNING_PROPERTIES:-$HOME/secrets/gymhive/key.properties}
  [ -f "$signing" ] || die "no signing file at $signing: the APK would be unsigned"

  say "Building the release APK for $API_BASE_URL"
  (
    cd "$root/Core.Mobile"
    GRADLE_OPTS="-Dorg.gradle.jvmargs=-Xmx3g -Dorg.gradle.daemon=false -Dorg.gradle.java.home=$jdk" \
      "$fvm" flutter build apk --release --dart-define=API_BASE_URL="$API_BASE_URL"
  )
fi
[ -s "$apk" ] || die "no APK at $apk"

say "Building the page"
out=$root/Core.Mobile/build/download-page
mkdir -p "$out/fonts"
fonts=(BarlowCondensed-ExtraBold.ttf IBMPlexSansArabic-Regular.ttf IBMPlexSansArabic-SemiBold.ttf)
for font in "${fonts[@]}"; do cp "$root/Core.Mobile/assets/fonts/$font" "$out/fonts/"; done
# The text goes through stdin: without a terminal, the qrcode tool reads it from there.
printf '%s' "$PUBLIC/gymhive.apk" | npx --yes qrcode@1.5.4 -t svg -o "$out/qr.svg" >/dev/null
python3 -I - "$root/deploy/download-page.html" "$out/qr.svg" "$out/index.html" \
  "$(date -r "$apk" +%Y-%m-%d)" "$(du -m "$apk" | cut -f1)" "$CONTACT_WHATSAPP" "$CONTACT_EMAIL" <<'PY'
import html, sys
template, qr, target, date, size, whatsapp, email = sys.argv[1:8]
digits = "".join(c for c in whatsapp if c.isdigit())
page = open(template, encoding="utf-8").read()
svg = open(qr, encoding="utf-8").read()
svg = svg[svg.index("<svg"):]
for key, value in (("{{QR}}", svg), ("{{BUILD_DATE}}", date), ("{{SIZE_MB}}", size),
                   ("{{WHATSAPP_DIGITS}}", digits),
                   ("{{WHATSAPP_LABEL}}", html.escape(whatsapp).replace(" ", "&nbsp;")),
                   ("{{EMAIL}}", html.escape(email))):
    if key not in page:
        sys.exit("placeholder missing from the template: " + key)
    page = page.replace(key, value)
open(target, "w", encoding="utf-8").write(page)
PY
echo "page: $out/index.html"

if [ "$dry_run" = true ]; then
  say "Dry run: nothing uploaded"
  exit 0
fi

say "Uploading"
# R2 uploads now and then fail with a network error, so each one gets three tries.
put() {
  local try
  for try in 1 2 3; do
    wrangler r2 object put "$@" && return 0
    sleep $((try * 5))
  done
  die "upload failed: $1"
}
if [ "$page_only" = false ]; then
  put "$BUCKET/gymhive.apk" --remote --file "$apk" \
    --content-type "$APK_TYPE" --content-disposition 'attachment; filename="gymhive.apk"' --cache-control no-store
fi
for font in "${fonts[@]}"; do
  put "$BUCKET/fonts/$font" --remote --file "$out/fonts/$font" \
    --content-type font/ttf --cache-control 'public, max-age=86400'
done
put "$BUCKET/index.html" --remote --file "$out/index.html" \
  --content-type 'text/html; charset=utf-8' --cache-control no-store

say "Verifying the public links"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
check() { # <name> <local file>
  local status
  status=$(curl -sS --max-time 600 -D "$tmp/headers" -o "$tmp/body" -w '%{http_code}' "$PUBLIC/$1")
  [ "$status" = 200 ] || die "$PUBLIC/$1 answered $status"
  [ "$(stat -c %s "$tmp/body")" = "$(stat -c %s "$2")" ] || die "$1: the public size differs"
  [ "$(sha256sum < "$tmp/body")" = "$(sha256sum < "$2")" ] || die "$1: the public checksum differs"
  if grep -qiE '^cf-cache-status: *(HIT|STALE|REVALIDATED|UPDATING)' "$tmp/headers"; then
    die "$1 was served from Cloudflare's cache; check the zone's cache rules"
  fi
  grep -qiE '^cache-control:.*no-store' "$tmp/headers" || die "$1: Cache-Control is not no-store"
  echo "ok: $PUBLIC/$1 200, $(stat -c %s "$2") bytes, sha256 $(sha256sum < "$2" | cut -c1-64)"
}
check gymhive.apk "$apk"
grep -qiE "^content-type: *$APK_TYPE" "$tmp/headers" || die "gymhive.apk: wrong Content-Type"
grep -qiE '^content-disposition: *attachment' "$tmp/headers" || die "gymhive.apk: not sent as an attachment"
# Cloudflare drops the email_off markers (they stop it hiding the address) from the page it serves.
sed -e 's/<!--email_off-->//' -e 's/<!--\/email_off-->//' "$out/index.html" > "$tmp/expected.html"
check index.html "$tmp/expected.html"

say "Published"
echo "Page: $PUBLIC/index.html"
echo "APK:  $PUBLIC/gymhive.apk"
