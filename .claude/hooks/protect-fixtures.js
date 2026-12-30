#!/usr/bin/env node
// PreToolUse hook: blocks AI edits to the answer key (test fixtures, expected outputs, labelled set).
// Exit code 2 blocks the tool call and shows stderr to Claude. A human edits these files, on purpose.
const protectedFragments = ["/tests/fixtures/", "/samples/statements/"];

let input = "";
process.stdin.on("data", (chunk) => (input += chunk));
process.stdin.on("end", () => {
  let target = "";
  try {
    const event = JSON.parse(input);
    const args = event.tool_input || {};
    target = args.file_path || args.notebook_path || args.path || "";
  } catch {
    process.exit(0); // not our input; never block on a parse problem
  }

  const normalised = String(target).replace(/\\/g, "/").toLowerCase();
  if (protectedFragments.some((fragment) => normalised.includes(fragment))) {
    process.stderr.write(
      "BLOCKED by the test integrity rule: fixtures, expected outputs and labels.csv are the answer key. " +
        "Do not change them to make a test pass. Fix the code instead, or stop and ask the human, " +
        "who decides whether the fixture itself is wrong.\n"
    );
    process.exit(2);
  }
  process.exit(0);
});
