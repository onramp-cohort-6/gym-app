# Finding: N2 (no organisation visible after sign-up) and N3 (no items under User management)

Status: investigation only, from the code. Not reproduced on a running app.

## N2: no organisation or workspace visible after sign-up

- The backend creates a personal workspace and an Admin membership on every registration
  (`Core.Application/Features/Auth/Commands/Register/RegisterCommandHandler.cs`, around lines 67-108).
  So the account exists with a workspace; the gap is not in the database.
- The frontend has the workspace UI already: the Account settings Workspaces section and the
  workspace switcher (`src/features/account/settings/sections/Workspaces`, `src/features/workspace-switcher`).
- Likely cause: the workspace is only visible in those places, and the switcher or Workspaces section
  is not in the main navigation, so a new user does not see it. That is a placement question, not a bug.
- To confirm on staging: sign up a new account, call `GET /api/v1/auth/my-workspaces`, and check that
  the switcher and the Account > Workspaces section show that one workspace.

## N3: no items under User management

- `src/configs/navigation.config.ts`: the "Users" item (`/users`) has no authority requirement, so it is
  visible to every signed-in user. "Platform", "Permissions" and "Roles" require `super_admin`.
- The collapsed parent has no authority either, so the vertical menu shows it
  (`VerticalCollapsedMenuItem` wraps children in `AuthorityCheck` with an empty list, which passes).
- So from the config alone, a normal user should still see "Users". "No items at all" needs a run:
  check the account's `authority` list in the session (the menu reads `user.authority`), and whether the
  Users route is hidden by a permission check on the page itself.
- To confirm on staging: sign in with the affected account, read `user.authority` from the session, and
  compare with the `super_admin` requirement on the other three items.

## Next step

Both items need the owner's account on staging. No code change is proposed until one of the checks
above shows a real cause.
