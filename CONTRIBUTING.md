# Contributing

Thanks for looking at VGN/VXE Keyboard Battery.

This project is a **standalone fork** of
[PyFlat's Device Battery Info](https://github.com/PyFlat/Device-Battery-Info), trimmed to VGN/VXE
keyboards (VGN VHUB's "weisheng" protocol). The widget UI, variables, events, trend and host
battery integration come from the original project. Changes that affect the UI should keep the
style and options of the original.

## Useful help

- **Add a supported model** (one line, if it uses the same protocol) or a new protocol. Read
  [docs/adding-a-device.md](docs/adding-a-device.md). Please say which model and connection (2.4G
  dongle or cable) you tested it on.
- **Report bugs** with the model, connection, Macro Deck version and the plugin log lines around the
  failed read.
- **Improve the docs.**

## Before you send a change

- `dotnet build` and `dotnet test` pass.
- `version` in `src/DeviceBatteryInfo/manifest.json` is bumped for any package you publish.
- If the change adds or removes a model, the README table, the model list and the Linux udev rule
  (plus its copy in `docs/linux-setup.md`) all match.
- Write comments and commit messages in English.

By contributing, you agree that your contribution is licensed under this project's
[MIT license](LICENSE).
