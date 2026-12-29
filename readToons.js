const fs = require('fs');
const path = require('path');

const sorts = [
    "PLAYING",
    "CHICKS",
    "DUDES",
    "ILLUSION",
    "FIFTY",
    "FIRST",
    "SECOND",
    "THIRD",
    "STORM",
    "ARSENAL",
    "SR",
    "SRSent",
    "DUALP",
    "SEISMIC",
    "SYMPHONY",
    "WILL",
    "REGEN",
    "NINJA",
    "AR-BEAM",
    "SJ",
    "VILLAN",
    "NYX",
    "SOLDIER",
    "SENTINELS",
    "SCRAPPERS",
    "DOMINATORS",
    "CHRISTMAS"
]

function readToons() {
    const data = fs.readFileSync(path.join(__dirname, 'playerslot.txt.alpha.withclass'), 'utf8');
    const lines = data.split(/\r?\n/).filter(line => line.trim());
    const names = lines.map(l => {
        const pieces = l.trim().split(',');
        const name = pieces[0].trim();
        const cls = pieces.length > 1 ? pieces[1] : "";
        const sortOrderString = pieces.length > 2 ? pieces[2].trim() : 'ZLAST';
        let sortOrder = sorts.indexOf(sortOrderString);
        if (sortOrder === -1) sortOrder = 99;
        let mainPower = '';
        let secondPower = '';
        let extra = '';
        const levelMatch = l.match(/(?:\((\d+)\)|(?:^|[\s,])(\d+))\s*[a-z]?\s*$/i);
        const level = levelMatch ? Number(levelMatch[1] || levelMatch[2]) : null;

        if (pieces.length > 4) {
            mainPower = pieces[3].trim();
            secondPower = pieces[4].trim();
            extra = pieces[5];
        }
        return { name, cls: cls.trim(), sortOrder, mainPower, secondPower, extra, level };
    });
    return names;
}

module.exports = readToons;