#!/usr/bin/env bash
# Deploys a release from this PC: the server stack first, with the tag's own deploy.sh, then the Android app.
#
#   deploy/deploy-latest.sh [tag] [--dry-run]
#
# No tag means the highest vX.Y.Z or vX.Y.Z-rc.N tag. --dry-run runs the read-only checks and prints every step
# that would change something, without doing it. Settings and secrets: deploy/staging/README.md, "One command
# from a PC". Never add "set -x" here: it would print secrets.
set -euo pipefail
umask 077

SECRETS=${GYMHIVE_SECRETS:-$HOME/secrets/gymhive}
BUCKET=gymhive-downloads

say() { printf '\n== %s\n' "$*"; }
plan() { printf 'would: %s\n' "$*"; }
die() { printf 'STOPPED: %s\n' "$*" >&2; exit 1; }

# setting <file> <KEY> [default]: one value from a KEY=value file in the secrets folder. The file is not sourced.
setting() {
  local value=''
  if [ -f "$SECRETS/$1" ]; then
    value=$(sed -n "s/^$2=//p" "$SECRETS/$1" | tail -n 1 | tr -d '\r' | sed -e 's/^"\(.*\)"$/\1/' -e "s/^'\(.*\)'$/\1/")
  fi
  printf '%s' "${value:-${3:-}}"
}

# Highest version of the tag names on stdin; a final release is higher than its own release candidates.
highest_tag() {
  { grep -E '^v[0-9]+\.[0-9]+\.[0-9]+(-rc\.[0-9]+)?$' || true; } | sed 's/-rc\./~rc./' | sort -V | tail -n 1 \
    | sed 's/~rc\./-rc./'
}

tag=''
dry_run=false
for arg in "$@"; do
  case "$arg" in
    --dry-run) dry_run=true ;;
    -*) die "unknown option: $arg" ;;
    *) [ -z "$tag" ] || die "only one tag"; tag=$arg ;;
  esac
done

root=$(git -C "$(dirname "${BASH_SOURCE[0]}")" rev-parse --show-toplevel)
cd "$root"

server=$(setting deploy.env SERVER)
stack=$(setting deploy.env STACK_DIR gym-stage)
images=$(setting deploy.env IMAGES ghcr.io/onramp-cohort-6/gym-app)
api_url=$(setting deploy.env API_BASE_URL https://gymhive-uat.yasserbr.dev)
public=$(setting deploy.env DOWNLOADS_URL https://downloads.yasserbr.dev)
# Other services on the same server, to check before and after; the gym is stopped if they stop answering.
read -r -a neighbours <<<"$(setting deploy.env NEIGHBOUR_HEALTH_URLS)"

[ -n "$server" ] || die "set SERVER=<ssh name> in $SECRETS/deploy.env"

say "Checks"
[ -z "$(git status --porcelain)" ] || die "the working tree has uncommitted files; run from a clean clone or worktree"
git fetch -q --tags origin
if [ -z "$tag" ]; then
  tag=$(git ls-remote --tags origin | sed -n 's|.*refs/tags/||p' | highest_tag)
  [ -n "$tag" ] || die "there is no release tag yet"
fi
[[ $tag =~ ^v[0-9]+\.[0-9]+\.[0-9]+(-rc\.[0-9]+)?$ ]] || die "not a release tag: $tag"
git ls-remote --exit-code --tags origin "refs/tags/$tag" >/dev/null || die "the tag $tag does not exist"
api=$images:$tag
migrator=$images-migrator:$tag
for image in "$api" "$migrator"; do
  docker manifest inspect "$image" >/dev/null 2>&1 || die "the image $image does not exist or cannot be read"
done
echo "tag $tag ($(git rev-parse --short "$tag^{commit}")), both images exist"

# Everything the mobile part needs is checked now, so it does not fail after the server was already updated.
r2_account=$(setting r2.env R2_ACCOUNT_ID)
r2_key=$(setting r2.env R2_ACCESS_KEY_ID)
r2_secret=$(setting r2.env R2_SECRET_ACCESS_KEY)
r2_endpoint=$(setting r2.env R2_ENDPOINT "https://$r2_account.r2.cloudflarestorage.com")
missing=()
[ -n "$r2_account" ] && [ -n "$r2_key" ] && [ -n "$r2_secret" ] || missing+=("$SECRETS/r2.env")
[ -f "$SECRETS/key.properties" ] || missing+=("$SECRETS/key.properties")
jdk=${APK_JAVA_HOME:-$(ls -d "$HOME"/development/jdk-2[1-9]* 2>/dev/null | sort -V | tail -n 1 || true)}
[ -x "$jdk/bin/java" ] || missing+=("a JDK 21 (APK_JAVA_HOME)")
fvm=$(command -v fvm || true)
[ -n "$fvm" ] || fvm=$HOME/.pub-cache/bin/fvm
[ -x "$fvm" ] || missing+=("fvm")
apksigner=${APKSIGNER:-$(ls "${ANDROID_HOME:-$HOME/Android/Sdk}"/build-tools/*/apksigner 2>/dev/null | sort -V | tail -n 1 || true)}
[ -x "$apksigner" ] || missing+=("apksigner (Android build tools)")

smoke_email=$(setting smoke.env SMOKE_EMAIL)
smoke_password=$(setting smoke.env SMOKE_PASSWORD)
if [ "$dry_run" = false ] && [ -t 0 ]; then
  [ -n "$smoke_email" ] || read -rp "Smoke account email: " smoke_email
  [ -n "$smoke_password" ] || { read -rsp "Smoke account password: " smoke_password; echo; }
fi
[ -n "$smoke_email" ] && [ -n "$smoke_password" ] || missing+=("the smoke account ($SECRETS/smoke.env)")

if [ "${#missing[@]}" -gt 0 ]; then
  printf 'missing: %s\n' "${missing[@]}" >&2
  [ "$dry_run" = true ] || die "nothing was changed"
fi

tmp=$(mktemp -d)
build_dir=''
cleanup() {
  [ -z "$build_dir" ] || git -C "$root" worktree remove --force "$build_dir" 2>/dev/null || true
  rm -rf "$tmp"
}
trap cleanup EXIT

exec 8>"${TMPDIR:-/tmp}/gymhive-deploy.lock"
if command -v flock >/dev/null 2>&1; then flock -n 8 || die "another deploy-latest is running on this PC"; fi

neighbours_ok() {
  local url code ok=0
  for url in ${neighbours[@]+"${neighbours[@]}"}; do
    code=$(curl -s -o /dev/null -w '%{http_code}' --max-time 20 "$url" || true)
    echo "$url $code"
    [ "$code" = 200 ] || ok=1
  done
  return $ok
}

# A value from the release the server runs now; image names are not secrets.
running() { ssh "$server" "sed -n 's/^$1=//p' $stack/release.env 2>/dev/null" </dev/null || true; }

rollback_help() {
  local old_api=$1 old_migrator=$2 backup=$3
  cat >&2 <<EOF

HOW TO ROLL BACK
The server ran: ${old_api:-nothing (first deploy)}
Backup taken before this deploy: ${backup:-none was taken; the database was not touched}

1) Put the previous version back (keeps the database; enough when its code works with the new migrations):
EOF
  local old_tag=${old_api##*:}
  if [[ $old_tag == "$tag" ]]; then
    echo "     it is the version just deployed: deploy an older tag instead (git tag -l 'v*')" >&2
  elif [[ $old_tag == v* ]]; then
    echo "     deploy/deploy-latest.sh $old_tag" >&2
  elif [ -n "$old_api" ]; then
    echo "     ssh -t $server 'cd $stack && IMAGE_API=$old_api IMAGE_MIGRATOR=$old_migrator SMOKE_EMAIL=<email> bash incoming-manual/deploy.sh'" >&2
  else
    echo "     nothing to go back to" >&2
  fi
  [ -n "$backup" ] && [ -n "$old_api" ] || return 0
  cat >&2 <<EOF

2) The new migrations break the previous version: restore the backup. Everything written since it is LOST.
     ssh $server
     cd $stack
     dc() { docker compose -f docker-compose.staging.yml --env-file .env --env-file release.env "\$@"; }
     dc stop api
     dc exec -T db sh -c 'dropdb --force -U "\$POSTGRES_USER" "\$POSTGRES_DB" && createdb -U "\$POSTGRES_USER" "\$POSTGRES_DB"'
     dc exec -T db sh -c 'pg_restore --exit-on-error --no-owner -U "\$POSTGRES_USER" -d "\$POSTGRES_DB"' < $backup
     IMAGE_API=$old_api IMAGE_MIGRATOR=$old_migrator dc up -d --no-deps api
EOF
}

say "Part 1: server $server:$stack"
if [ "$dry_run" = true ]; then
  plan "check the other services: ${neighbours[*]:-none configured}"
  plan "copy docker-compose.staging.yml, deploy.sh and smoke.sh of $tag to $stack/incoming-manual/"
  plan "run deploy.sh there with IMAGE_API=$api IMAGE_MIGRATOR=$migrator (lock, backup, migrate, start, smoke test)"
else
  neighbours_ok || die "another service on the server is not healthy; nothing was changed"
  for file in docker-compose.staging.yml deploy.sh smoke.sh; do
    git show "$tag:deploy/staging/$file" > "$tmp/$file"
  done
  old_api=$(running IMAGE_API)
  old_migrator=$(running IMAGE_MIGRATOR)
  ssh "$server" "mkdir -p $stack/incoming-manual" </dev/null
  scp -q "$tmp/docker-compose.staging.yml" "$tmp/deploy.sh" "$tmp/smoke.sh" "$server:$stack/incoming-manual/"

  # The values go to the server on standard input, so they are never on a command line or in a file there.
  status=0
  {
    echo 'set -euo pipefail'
    echo 'main() {'
    printf 'export IMAGE_API=%q IMAGE_MIGRATOR=%q SMOKE_WAIT_SECONDS=300\n' "$api" "$migrator"
    printf 'export SMOKE_EMAIL=%q SMOKE_PASSWORD=%q\n' "$smoke_email" "$smoke_password"
    ghcr_token=$(setting ghcr.env GHCR_TOKEN)
    if [ -n "$ghcr_token" ]; then
      printf 'export GHCR_USER=%q GHCR_TOKEN=%q\n' "$(setting ghcr.env GHCR_USER)" "$ghcr_token"
    fi
    printf 'cd %q\n' "$stack"
    echo 'bash incoming-manual/deploy.sh </dev/null'
    echo '}'
    echo 'main'
  } | ssh "$server" 'bash -s' 2>&1 | tee "$tmp/server.log" || status=$?

  neighbours_healthy=true
  if ! neighbours_ok; then
    neighbours_healthy=false
    echo "Stopping the gym containers (data is kept)"
    ssh "$server" "cd $stack && docker compose -f docker-compose.staging.yml --env-file .env --env-file release.env stop" </dev/null || true
  fi
  if [ "$status" != 0 ] || [ "$neighbours_healthy" = false ]; then
    backup=$(sed -n 's/^== Backup: //p' "$tmp/server.log" | tail -n 1)
    rollback_help "$old_api" "$old_migrator" "$backup"
    die "the server deploy failed; the app was not built or uploaded"
  fi
fi

say "Part 2: Android app"
version=${tag#v}
# Minutes since 1970: always higher than the build before, and far below Android's limit.
build_number=$(($(date +%s) / 60))
versioned=gymhive-$tag.apk

# r2 <curl arguments> <object key>: a signed request to the bucket. The key pair goes through standard input.
r2() {
  local key=${*: -1}
  printf 'user = "%s:%s"\n' "$r2_key" "$r2_secret" \
    | curl -sS -K - --aws-sigv4 aws:amz:auto:s3 -H 'x-amz-content-sha256: UNSIGNED-PAYLOAD' \
      "${@:1:$#-1}" "$r2_endpoint/$BUCKET/$key"
}
# upload <file> <key> <cache control>
upload() {
  r2 --fail --retry 3 --retry-all-errors -o /dev/null --upload-file "$1" \
    -H 'Content-Type: application/vnd.android.package-archive' \
    -H 'Content-Disposition: attachment; filename="gymhive.apk"' \
    -H "Cache-Control: $3" "$2" || die "upload of $2 failed; the server is already on $tag: run this again"
}
# The public file must be byte for byte the one uploaded.
verify() {
  curl -sS --fail --retry 3 -o "$tmp/public.apk" "$public/$1" || die "cannot download $public/$1"
  cmp -s "$2" "$tmp/public.apk" || die "$public/$1 differs from the uploaded file"
  echo "ok: $public/$1"
}
signed_by_release_key() {
  local certs
  certs=$(JAVA_HOME=$jdk "$apksigner" verify --print-certs "$1" 2>/dev/null) || return 1
  ! grep -q 'CN=Android Debug' <<<"$certs"
}

if [ "$dry_run" = true ]; then
  plan "reuse $versioned if the bucket already has it; otherwise:"
  plan "check out $tag in a temporary worktree and build it: version $version, code $build_number, API $api_url"
  plan "refuse an APK that is unsigned or signed with the debug key"
  plan "upload $versioned (cached a year) and gymhive.apk (no-cache) to $BUCKET, then compare the public files"
  say "Dry run: nothing was changed"
  exit 0
fi

apk=$tmp/$versioned
exists=$(r2 -o /dev/null -w '%{http_code}' --head "$versioned") || die "cannot reach R2"
case "$exists" in
  200)
    echo "$versioned is already uploaded; using it"
    r2 --fail -o "$apk" "$versioned" || die "cannot read $versioned from R2"
    signed_by_release_key "$apk" || die "$versioned in the bucket is not signed with the release key"
    ;;
  404)
    build_dir=$tmp/source
    git worktree add -q --detach "$build_dir" "$tag"
    (
      cd "$build_dir/Core.Mobile"
      export GYMHIVE_SIGNING_PROPERTIES=$SECRETS/key.properties
      export GRADLE_OPTS="-Dorg.gradle.jvmargs=-Xmx3g -Dorg.gradle.daemon=false -Dorg.gradle.java.home=$jdk"
      "$fvm" flutter build apk --release --build-name="$version" --build-number="$build_number" \
        --dart-define=API_BASE_URL="$api_url"
    ) || die "the build failed; the server is already on $tag"
    cp "$build_dir/Core.Mobile/build/app/outputs/flutter-apk/app-release.apk" "$apk"
    signed_by_release_key "$apk" \
      || die "the APK is unsigned or debug-signed (does $tag include release signing?); nothing was uploaded"
    upload "$apk" "$versioned" 'public, max-age=31536000, immutable'
    ;;
  *) die "R2 answered $exists for $versioned" ;;
esac
verify "$versioned" "$apk"
upload "$apk" gymhive.apk no-cache
verify gymhive.apk "$apk"

say "Done: $tag is on the server and $public/gymhive.apk"
