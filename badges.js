const fs = require('fs');
const readline = require('readline');
const account = require('./account.js');


const logs = `e:/games/homecoming/accounts/${account}/logs/chatlog`;
const today = new Date();
const year = today.toLocaleString('default', { year: 'numeric' });
const month = today.toLocaleString('default', { month: '2-digit' });
const day = today.toLocaleString('default', { day: '2-digit' });
const filename = `${logs} ${year}-${month}-${day}.txt`;
const ending = 'has been selected as new title\.';
const garbage = '\d\d . has been selected as new title\.'
const regex = new RegExp(ending + '$');
const bad = new RegExp(garbage + '$')


const fileStream = fs.createReadStream(filename);

const rl = readline.createInterface({
    input: fileStream,
    crlfDelay: Infinity
});

rl.on('line', (line) => {
    if (regex.test(line.trimEnd())) {
        console.log(line, bad.test(line.trimEnd()));
    } else {
        //console.log(line)
    }
});

rl.on('close', () => {
    console.log('File reading completed.');
});