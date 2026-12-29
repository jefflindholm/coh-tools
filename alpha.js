const fs = require('fs');

let order = 1;

try {
  const data = fs.readFileSync('playerslot.txt', 'utf8');
  const lines = data.split(/\r?\n/);
  const names = lines.map(l => {
    const pieces = l.split('" "');
    return pieces.length > 2 ? pieces[2] : "";
  })
  names.sort();

  const data2 = fs.readFileSync('playerslot.txt.alpha.withclass', 'utf8');
  const lines2 = data2.split(/\r?\n/);
  const names2 = lines2.map(l => l.split(',')[0].trim());

  for (let i = 0; i < names.length; i++) {
    const name = names[i];
    if (names2.indexOf(name) === -1) console.log(`missing ${name}`);
    order += 1;
  }
  for (let i = 0; i < names2.length; i++) {
    const name = names2[i];
    if (names.indexOf(name) === -1) console.log(`missing ${name}`);
    order += 1;
  }
} catch (err) {
  console.error(err);
}