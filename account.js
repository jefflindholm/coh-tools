const path = require("node:path");
const { loadEnvFile } = require("node:process");

loadEnvFile(path.join(__dirname, ".env"));

const account = process.env.ACCOUNT;
if (!account) {
  throw new Error("ACCOUNT must be set in .env or the environment.");
}

module.exports = account;
