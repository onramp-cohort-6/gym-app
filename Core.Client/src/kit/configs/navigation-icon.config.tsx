// Compatibility shim — the nav icon map is app-owned and lives in
// `@/configs/navigation-icon.config` so a downstream app can add product
// icon keys without editing kit files. The kit menu/search templates still
// import this path; keep the re-export and add no icons here.
// (Owner-approved narrow exception to the no-kit-edit rule, F1 nav seam.)
export { default } from '@/configs/navigation-icon.config'
export type { NavigationIcons } from '@/configs/navigation-icon.config'
