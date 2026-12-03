### Description

<!-- What the pull request does. Present tense, a short list if there are several changes. -->

### Link to issue or plan phase

<!-- An issue link, or the Plan.md phase this belongs to. Leave empty if none. -->

### Steps to QA

<!-- How to check the change: commands to run, pages to open, requests to send. -->

### Screenshots

<!-- For UI changes only. -->

### Checklist

- [ ] Branched from `development`; commits are Conventional Commits with explicit paths
- [ ] `dotnet build BackendStarter.slnx` passes (backend changes)
- [ ] `npm run lint` and `npm run build` pass in `Core.Client` (client changes)
- [ ] New .NET tests have `/// <summary>` XML docs
- [ ] Docs and API collections updated if an endpoint, config key or phase status changed
- [ ] No secrets, and nothing added to `Core.Client/src/kit` or `src/core`
- [ ] Starter code changes are small (see `STARTERS.md` for what is worth porting back)
