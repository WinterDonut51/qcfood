const vscode = require('vscode');
const path = require('path');

function activate(context) {
  const item = vscode.window.createStatusBarItem(vscode.StatusBarAlignment.Left, 100);
  item.text = '$(device-mobile) Phone';
  item.tooltip = 'Mirror the phone with scrcpy';
  item.command = 'qcfood.phoneScreen';
  item.show();
  context.subscriptions.push(item);

  const cmd = vscode.commands.registerCommand('qcfood.phoneScreen', () => {
    const folders = vscode.workspace.workspaceFolders;
    if (!folders || !folders.length) {
      vscode.window.showErrorMessage('Open the QCFood folder first.');
      return;
    }
    const script = path.join(folders[0].uri.fsPath, 'tools', 'screen.ps1');
    const term = vscode.window.createTerminal({ name: 'Phone Screen' });
    term.show();
    term.sendText('powershell -NoProfile -ExecutionPolicy Bypass -File "' + script + '" -MaxSize 1000');
  });
  context.subscriptions.push(cmd);
}

function deactivate() {}

module.exports = { activate, deactivate };