# Contributing

Bug reports, ideas and code are all welcome. For a large change, open an issue first so we can agree on the approach.

## Build it

You need Windows 10 or 11, and nothing else. The compiler comes with Windows.

```bat
git clone <this repository's address>
cd handsfree
build.cmd
```

The app appears at `dist\Handsfree.exe`.

## Test it

```bat
build.cmd test
```

This uses stand-in servers, so it needs no keys and costs nothing. To check real clicking, typing and drawing, run `dist\Smoke.exe` and leave the mouse alone for a few seconds. It opens Notepad, a panel in Edge and the app itself. `dist\Browsers.exe` runs the app in Chrome and Edge on sample pages, with scripted replies standing in for Claude. Use a spare PC or virtual machine for that one, because it minimises your windows. The README screenshots come from it, through the **Pictures** workflow.

Both also run on every pull request.

## Ground rules

- Keep the code to C# 5, because that is what the built-in compiler understands.
- Add no third-party packages without discussing it first.
- Add a test when you fix a bug or change behaviour.
- Update the documents when users will notice the change, and add a line to [CHANGELOG.md](CHANGELOG.md).
- If you change what is sent or stored, update [PRIVACY.md](PRIVACY.md) in the same pull request.
- Never commit API keys or private screenshots.

By contributing, you agree that your work is released under the [MIT licence](LICENSE). Please follow the [code of conduct](CODE_OF_CONDUCT.md).

## Make a release

1. Update the version in `src/App.cs` and the changelog, and merge to `main`.
2. On GitHub, open **Actions > Release > Run workflow**.

GitHub builds the app, tests it on a Windows desktop, and publishes it as a pre-release with its checksum. If a test fails, nothing is published.
