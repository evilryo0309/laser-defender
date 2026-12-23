// Runs a command away from the desktop in use, so a check never opens a window, takes the keyboard focus or moves the
// mouse of the person at the computer.
import { fileURLToPath } from 'node:url';

const SCRIPT = fileURLToPath(new URL('./offscreen.ps1', import.meta.url));
const quoted = (arg) => `"${arg.replace(/(\\*)"/g, '$1$1\\"').replace(/(\\+)$/, '$1$1')}"`;

/**
 * Gives what to spawn to run `program` on its own Windows desktop. `ownMouse` also gives it a mouse of its own, which a
 * browser needs: a page that locks the mouse would else trap the real one. Other systems run the program as it is.
 */
export function offscreen(program, args, { ownMouse = false } = {}) {
  if (process.platform !== 'win32') return { program, args, env: {} };
  return {
    program: 'powershell.exe',
    args: ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File', SCRIPT, ...(ownMouse ? ['-OwnMouse'] : [])],
    env: { OFFSCREEN_COMMAND: [program, ...args].map(quoted).join(' ') },
  };
}
