const { copyFileSync } = require("node:fs");
const account = require("./account.js");

const gamePlayerslot = `C:/games/Homecoming/accounts/${account}/playerslot.txt`;
const localPlayerslot = "playerslot.txt";
const direction = process.argv[2];

if (direction === "get") {
  copyFileSync(gamePlayerslot, localPlayerslot);
} else if (direction === "send") {
  copyFileSync(localPlayerslot, gamePlayerslot);
} else {
  throw new Error('Expected "get" or "send".');
}
