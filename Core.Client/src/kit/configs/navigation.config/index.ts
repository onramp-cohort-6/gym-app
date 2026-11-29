// Compatibility shim — the navigation tree is app-owned and lives in
// `@/configs/navigation.config` so a downstream app can change it without
// editing kit files. The kit nav templates still import this path; keep the
// re-export and add no entries here.
// (Owner-approved narrow exception to the no-kit-edit rule, F1 nav seam.)
export { default } from '@/configs/navigation.config'
