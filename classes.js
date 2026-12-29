const readToons = require('./readToons.js');
const account = require('./account.js');
let order = -1;

function compare(d, e) {
  let r = d.sortOrder - e.sortOrder;
  //let r = d.sortOrder.localeCompare(e.sortOrder);

  if (r === 0) {
    r = d.cls.localeCompare(e.cls);
    if (r == 0) r = d.name.localeCompare(e.name);
  }
  return r;
}

try {
  const names = readToons();
  names.sort(compare);
  console.error(names.map(n => { return { n: n.name, s: n.sortOrder }; }));

  let sortOrder = 99;
  let cls = "aa"
  for (let i = 0; i < names.length; i++) {
    const name = names[i].name;
    if (names[i].sortOrder !== sortOrder) {
      const base = (order / 10) + 1;
      order = Math.floor(base) * 10;
    } else if (names[i].cls !== cls && names[i].sortOrder === 99) {
      const base = (order / 10) + 1;
      order = Math.floor(base) * 10;
      cls = names[i].cls;
    } else {
      order += 1;
    }
    sortOrder = names[i].sortOrder;
    console.log(`"${account}" "Excelsior" "${name}" "${order}"`);
  }
  //console.log(names);
} catch (err) {
  console.error(err);
}