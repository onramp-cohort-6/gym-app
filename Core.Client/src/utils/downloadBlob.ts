/**
 * Triggers a browser "Save As" for an in-memory Blob — the shared primitive
 * behind every CSV export button (pms-frontend-plan.md Phase F1). No such
 * download pattern existed anywhere in this codebase before (only
 * `createObjectURL` for image previews, e.g. avatar upload) — this is the
 * first.
 *
 * `URL.createObjectURL` + a synthetic `<a download>` click is the standard
 * approach: fetch responses can't be handed to `<a href>` directly, and
 * there is no other cross-browser way to name the downloaded file from
 * script. The object URL is revoked right after the click so the Blob isn't
 * kept alive in memory for the lifetime of the page.
 */
export function downloadBlob(blob: Blob, filename: string): void {
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = filename
    document.body.appendChild(link)
    link.click()
    link.remove()
    URL.revokeObjectURL(url)
}
