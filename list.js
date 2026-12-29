const readToons = require('./readToons.js');

const fields = {
  name: toon => toon.name,
  class: toon => toon.cls,
  primary: toon => toon.mainPower,
  secondary: toon => toon.secondPower,
  level: toon => toon.level === null ? '' : String(toon.level)
};

function usage() {
  console.log('Usage: node list.js [name=TEXT] [class=TEXT] [primary=TEXT] [secondary=TEXT] [level=NUMBER]');
  console.log('Values are case-insensitive; text fields match partial values. Filters can also be passed as --name TEXT.');
}

function parseFilters(args) {
  const filters = {};

  for (let i = 0; i < args.length; i++) {
    let arg = args[i];
    if (arg === '--help' || arg === '-h') {
      return null;
    }

    arg = arg.replace(/^--/, '');
    const equalsIndex = arg.indexOf('=');
    let key;
    let value;

    if (equalsIndex >= 0) {
      key = arg.slice(0, equalsIndex).toLowerCase();
      value = arg.slice(equalsIndex + 1);
    } else {
      key = arg.toLowerCase();
      if (!Object.prototype.hasOwnProperty.call(fields, key)) {
        throw new Error(`Unknown filter: ${arg}`);
      }
      if (i + 1 >= args.length) {
        throw new Error(`Missing value for ${arg}`);
      }
      value = args[++i];
    }

    if (!Object.prototype.hasOwnProperty.call(fields, key)) {
      throw new Error(`Unknown filter: ${key}`);
    }
    if (!value.trim()) {
      throw new Error(`Filter value for ${key} cannot be empty`);
    }
    filters[key] = value.trim();
  }

  return filters;
}

function matches(toon, filters) {
  return Object.entries(filters).every(([key, query]) => {
    const value = fields[key](toon);
    if (key === 'level') {
      return value === query;
    }
    return value.toLocaleLowerCase().includes(query.toLocaleLowerCase());
  });
}

try {
  const filters = parseFilters(process.argv.slice(2));
  if (filters === null || Object.keys(filters).length === 0) {
    usage();
    process.exitCode = filters === null ? 0 : 2;
  } else {
    const results = readToons().filter(toon => matches(toon, filters));
    if (results.length === 0) {
      console.log('No matching characters.');
    } else {
      for (const toon of results) {
        const level = toon.level === null ? '?' : toon.level;
        console.log(`${toon.name} | ${toon.cls} | ${toon.mainPower} / ${toon.secondPower} | level ${level}`);
      }
    }
  }
} catch (error) {
  console.error(error.message);
  usage();
  process.exitCode = 2;
}