const readToons = require('./readToons.js');

let order = -1;

function compare(d, e) {
    let r = d.cls.localeCompare(e.cls);
    if (r == 0) {
        r = d.name.localeCompare(e.name);
    }
    return r;
}

try {
    const names = readToons();
    names.sort(compare);

    let cls = '';
    let pow1 = '';
    let pow2 = '';
    for (let i = 2; i < process.argv.length; i++) {
        let parts = process.argv[i].split('=');
        if (parts[0].toLowerCase() === 'class') cls = parts[1];
        else if (parts[0].toLowerCase() === 'main' || parts[0].toLowerCase() === 'primary') pow1 = parts[1];
        else if (parts[0].toLowerCase() === 'second' || parts[0].toLowerCase() === 'secondary') pow2 = parts[1];
        else cls = parts[0];
    }
    console.log(`---- ${cls} [${pow1}/${pow2}] ----`);
    names.map(n => {
        if (((cls !== '' && n.cls === cls) || cls === '')
            && ((pow1 !== '' && n.mainPower === pow1) || pow1 === '')
            && ((pow2 !== '' && n.secondPower === pow2) || pow2 == '')) {
            let power = `[${n.mainPower} / ${n.secondPower}]`;
            console.log(`${n.name.padEnd(20)} ${power.padEnd(30)} ${n.cls.padEnd(10)} - ${n.extra} [${n.pageNo}]`);
        }
    })

} catch (err) {
    console.error(err);
}
