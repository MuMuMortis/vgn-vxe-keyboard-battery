# Setting up VGN/VXE Keyboard Battery on Linux

The plugin reads the keyboard's battery directly over USB (its 2.4G dongle or the cable). Linux
creates a file for each HID device (`/dev/hidraw0`, `/dev/hidraw1`, ...) and by default only root may
open it. If Macro Deck shows the problem *"Linux needs a one-time permission to read a device"* for
this plugin, this page is the fix.

## What the rule does

A udev rule tells Linux to give **the user logged in at this computer** access to the hidraw nodes of
the supported keyboards, by USB vendor and product id, and nothing else. Nothing runs as root, and
other users on the machine get no access.

Keep in mind what the access means: any program you run can then talk to these devices directly,
including reading what is typed on the keyboard. Only install the rule if you use one of these
keyboards with the plugin.

## Install the rule

Open a terminal and paste this block (bash, zsh and fish understand it). It writes the rule to
`/etc/udev/rules.d/` and applies it:

```bash
sudo tee /etc/udev/rules.d/70-vgn-vxe-keyboard-battery.rules > /dev/null <<'EOF'
# Lets the user logged in at the seat open the hidraw nodes of the keyboards this plugin reads,
# and nothing else: one line per supported USB product id, never a whole vendor.
# The file name must sort before 73-seat-late.rules, which is where the uaccess tag is applied.
# Install it as described in docs/linux-setup.md.

# VXE V87, VXE75, VXE75 V2 and the VGN weisheng keyboards on the 320F cable or 2.4G dongle
SUBSYSTEM=="hidraw", ATTRS{idVendor}=="320f", ATTRS{idProduct}=="5088", TAG+="uaccess"
SUBSYSTEM=="hidraw", ATTRS{idVendor}=="320f", ATTRS{idProduct}=="5055", TAG+="uaccess"
# VGN S87
SUBSYSTEM=="hidraw", ATTRS{idVendor}=="373b", ATTRS{idProduct}=="1029", TAG+="uaccess"
SUBSYSTEM=="hidraw", ATTRS{idVendor}=="373b", ATTRS{idProduct}=="1028", TAG+="uaccess"
EOF
sudo udevadm control --reload-rules
sudo udevadm trigger --subsystem-match=hidraw
```

Then **unplug the keyboard (or its USB dongle) and plug it back in**. The problem in Macro Deck
disappears on its own at the plugin's next battery read. No restart is needed.

The same rule is in the repository as
[packaging/linux/70-vgn-vxe-keyboard-battery.rules](../packaging/linux/70-vgn-vxe-keyboard-battery.rules).
Never install a udev rule you have not read: a rule can run any program as root.

## Check that it worked

```bash
ls -l /dev/hidraw*
```

The nodes of your keyboard now end in a `+` (for example `crw-rw----+`), which means an extra
permission is attached. `getfacl /dev/hidraw0` should list your user name with `rw-`.

## If it still does not work

- **The rule file name must start with `70-`** (or any number below 73). Linux applies the permission in
  `73-seat-late.rules`, and a rule that runs later has no effect.
- **Your distribution needs systemd** (true for Ubuntu, Fedora, Debian, Arch, openSUSE and most others).
  The rule relies on systemd granting access to the logged-in user.
- **A keyboard connected over Bluetooth** is not covered by this rule. The plugin only reads the 2.4G
  dongle and the USB cable.
- **Updating the plugin can add new models.** If a newly supported keyboard shows the problem again,
  run the install block once more to get the updated rule.

## Removing it

```bash
sudo rm /etc/udev/rules.d/70-vgn-vxe-keyboard-battery.rules
sudo udevadm control --reload-rules
```
