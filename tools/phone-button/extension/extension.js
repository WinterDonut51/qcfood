const vscode = require('vscode');
const path = require('path');
const fs = require('fs');
const os = require('os');
const { exec } = require('child_process');

const AVD = 'Galaxy_S24_Sim';
const EXE = process.platform === 'win32' ? '.exe' : '';

function sdkRoot() {
  return process.env.ANDROID_SDK_ROOT || process.env.ANDROID_HOME ||
    path.join(os.homedir(), 'AppData', 'Local', 'Android', 'Sdk');
}

const emulatorExe = () => path.join(sdkRoot(), 'emulator', 'emulator' + EXE);
const adbExe = () => path.join(sdkRoot(), 'platform-tools', 'adb' + EXE);

function run(cmd) {
  return new Promise((resolve) => {
    exec(cmd, { windowsHide: true }, (err, stdout, stderr) => {
      resolve({ ok: !err, out: (stdout || '') + (stderr || '') });
    });
  });
}

async function emulatorRunning() {
  const { out } = await run('"' + adbExe() + '" devices');
  return /^emulator-\d+\s+device/m.test(out);
}

function activate(context) {
  const scrcpy = vscode.window.createStatusBarItem(vscode.StatusBarAlignment.Left, 100);
  scrcpy.text = '$(device-mobile) Scrcpy';
  scrcpy.tooltip = 'Mirror the phone with scrcpy';
  scrcpy.command = 'qcfood.phoneScreen';
  scrcpy.show();
  context.subscriptions.push(scrcpy);

  const emulator = vscode.window.createStatusBarItem(vscode.StatusBarAlignment.Left, 99);
  emulator.text = '$(device-mobile) Emulator';
  emulator.tooltip = 'Start the ' + AVD + ' emulator with Quick Boot';
  emulator.command = 'qcfood.startSim';
  emulator.show();
  context.subscriptions.push(emulator);

  context.subscriptions.push(vscode.commands.registerCommand('qcfood.phoneScreen', () => {
    const folders = vscode.workspace.workspaceFolders;
    if (!folders || !folders.length) {
      vscode.window.showErrorMessage('Open the QCFood folder first.');
      return;
    }
    const script = path.join(folders[0].uri.fsPath, 'Scrcpy', 'screen.ps1');
    const term = vscode.window.createTerminal({ name: 'Phone Screen' });
    term.show();
    term.sendText('powershell -NoProfile -ExecutionPolicy Bypass -File "' + script + '"');
  }));

  context.subscriptions.push(vscode.commands.registerCommand('qcfood.startSim', async () => {
    const exe = emulatorExe();
    if (!fs.existsSync(exe)) {
      vscode.window.showErrorMessage('Emulator not found at ' + exe + '. Run the Android SDK setup first.');
      return;
    }

    const accel = await run('"' + exe + '" -accel-check');
    if (!accel.ok) {
      const pick = await vscode.window.showErrorMessage(
        'The emulator needs hardware acceleration, but Intel VT-x is disabled in BIOS. ' +
        'Enable it in BIOS/UEFI, then click Emulator again.',
        'Open acceleration docs'
      );
      if (pick) {
        vscode.env.openExternal(vscode.Uri.parse(
          'https://developer.android.com/studio/run/emulator-acceleration#vm-windows'));
      }
      return;
    }

    if (await emulatorRunning()) {
      vscode.window.showInformationMessage(AVD + ' is already running.');
      return;
    }

    const term = vscode.window.createTerminal({ name: 'Emulator' });
    term.show();
    // Quick Boot: deliberately no -no-snapshot / -no-snapshot-load.
    term.sendText('& "' + exe + '" -avd ' + AVD + ' -gpu host');
  }));
}

function deactivate() {}

module.exports = { activate, deactivate };