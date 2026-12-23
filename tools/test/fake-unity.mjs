// Stands in for Unity's `unity` command. FAKE_UNITY_PLAN is a JSON file:
// [{ "when": "<first args, joined by spaces>", "exit": 0, "stdout": "", "files": { "<path>": "<text>" } }]
// "desktop": "<path>" writes the name of the Windows desktop this process runs on to that file.
// Every call is appended to <plan>.calls as one JSON array of arguments.
import { appendFileSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { dirname } from 'node:path';

const planPath = process.env.FAKE_UNITY_PLAN;
const args = process.argv.slice(2);
appendFileSync(`${planPath}.calls`, `${JSON.stringify(args)}\n`);

const step = JSON.parse(readFileSync(planPath, 'utf8')).find((s) => args.join(' ').startsWith(s.when));
if (!step) {
  console.error(`fake unity: no plan for ${args.join(' ')}`);
  process.exit(99);
}
for (const [path, text] of Object.entries(step.files ?? {})) {
  mkdirSync(dirname(path), { recursive: true });
  writeFileSync(path, text);
}
if (step.desktop) {
  const { stdout } = spawnSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', `
    $u = Add-Type -Name U -Namespace W -PassThru -MemberDefinition '
      [DllImport("user32.dll")] public static extern IntPtr GetThreadDesktop(uint id);
      [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
      [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool GetUserObjectInformationW(IntPtr h, int i, System.Text.StringBuilder s, int n, out int need);'
    $name = New-Object Text.StringBuilder 200; $need = 0
    [void]$u::GetUserObjectInformationW($u::GetThreadDesktop($u::GetCurrentThreadId()), 2, $name, 400, [ref]$need)
    [Console]::Write($name.ToString())`], { encoding: 'utf8', windowsHide: true });
  writeFileSync(step.desktop, stdout);
}
process.stdout.write(step.stdout ?? '');
process.exitCode = step.exit ?? 0;
