/** The list ffmpeg's concat reader wants: each frame, and how long it stays. `at` is in seconds. */
export function filmList(frames) {
  const inOrder = [...frames].sort((a, b) => a.at - b.at).filter(({ at }, i, all) => i === 0 || at > all[i - 1].at);
  const lines = inOrder.map(({ file, at }, i) => {
    const next = inOrder[i + 1];
    return next ? `file ${file}\nduration ${(next.at - at).toFixed(4)}\n` : `file ${file}\n`;
  });
  return `ffconcat version 1.0\n${lines.join('')}`;
}
