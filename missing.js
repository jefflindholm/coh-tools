const fs = require('fs');
const path = require('path');

function readPlayerNames(fileName, parseName) {
  const contents = fs.readFileSync(path.join(__dirname, fileName), 'utf8');

  return contents
    .split(/\r?\n/)
    .map(line => parseName(line.replace(/^\uFEFF/, '').trim()))
    .filter(Boolean);
}

function findMissingNames() {
  const slotNames = readPlayerNames('playerslot.txt', line => {
    const fields = line.split('" "');
    return fields.length > 2 ? fields[2].replace(/"$/, '') : '';
  });
  const alphaNames = readPlayerNames(
    'playerslot.txt.alpha.withclass',
    line => line.split(',')[0].trim()
  );
  const slotNameSet = new Set(slotNames);
  const alphaNameSet = new Set(alphaNames);

  for (const name of slotNameSet) {
    if (!alphaNameSet.has(name)) {
      console.log(`Missing from playerslot.txt.alpha.withclass: ${name}`);
    }
  }

  for (const name of alphaNameSet) {
    if (!slotNameSet.has(name)) {
      console.log(`Missing from playerslot.txt: ${name}`);
    }
  }
}

if (require.main === module) {
  findMissingNames();
}

module.exports = findMissingNames;