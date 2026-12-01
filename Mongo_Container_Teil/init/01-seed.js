// ---------------------------------------------------------------------------
// Legt die Datenbank "shop" mit der Collection "orders" an und befüllt sie.
// Modell: EMBEDDED ("optimiert auf Frontend")
//   Order { orderDate, customer { ... }, items [ { ... } ] }
//
// Läuft automatisch beim ERSTEN Start des Containers (leeres Volume).
// Anzahl über Umgebungsvariable SEED_ORDERS (Standard 1000).
// Gleicher Seed → bei gleicher Anzahl immer dieselben Daten.
// ---------------------------------------------------------------------------

const DB_NAME = "shop";
const ORDER_COUNT = parseInt(process.env.SEED_ORDERS || "1000", 10);
const ITEM_COUNT = 200;
const CUSTOMER_COUNT = Math.max(10, Math.floor(ORDER_COUNT / 10));
const BATCH_SIZE = 10000;

const DATE_FROM = Date.UTC(2023, 0, 1);   // 01.01.2023
const DATE_TO = Date.UTC(2026, 0, 1);     // bis 31.12.2025

// ---------- Zufallsgenerator mit festem Seed (mulberry32) ----------
let seed = 42;
function random() {
  seed |= 0;
  seed = (seed + 0x6d2b79f5) | 0;
  let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
  t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
  return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
}
const randInt = (min, max) => min + Math.floor(random() * (max - min + 1));
const pick = (arr) => arr[Math.floor(random() * arr.length)];

// ---------- Stammdaten ----------
const firstNames = ["Anna", "Lukas", "Sarah", "David", "Lena", "Jakob", "Laura", "Elias", "Julia", "Maximilian",
  "Sophie", "Felix", "Hannah", "Paul", "Lea", "Tobias", "Marie", "Simon", "Emma", "Florian",
  "Ali", "Ayse", "Mehmet", "Zeynep", "Nikola", "Ivana", "Jan", "Katharina"];
const lastNames = ["Huber", "Gruber", "Wagner", "Müller", "Pichler", "Steiner", "Moser", "Mayer", "Hofer", "Leitner",
  "Berger", "Fuchs", "Eder", "Fischer", "Schmid", "Winkler", "Weber", "Schwarz", "Maier", "Schneider",
  "Yilmaz", "Kaya", "Novak", "Horvat", "Rahman", "Hossain", "Bauer", "Wolf", "Lang", "Baumgartner"];

const adjectives = ["Ergonomisch", "Kabellos", "Kompakt", "Robust", "Premium", "Leicht", "Smart", "Klassisch", "Modern", "Faltbar"];
const products = ["Tastatur", "Maus", "Monitor", "Headset", "Lautsprecher", "Webcam", "USB-Hub", "Ladekabel",
  "Rucksack", "Schreibtischlampe", "Notizbuch", "Kugelschreiber", "Powerbank", "SSD", "Mikrofon",
  "Bürostuhl", "Laptopständer", "Mauspad", "Router", "Drucker"];
const models = ["Pro", "Air", "Max", "Mini", "Plus", "X", "Lite", "Ultra"];
const features = ["mit langer Akkulaufzeit", "aus recyceltem Material", "mit USB-C Anschluss", "in Schwarz",
  "in Weiß", "mit 2 Jahren Garantie", "für Home-Office", "für Gaming", "besonders leise", "platzsparend"];

const umlaut = (s) => s.toLowerCase().replace(/ä/g, "ae").replace(/ö/g, "oe").replace(/ü/g, "ue").replace(/ß/g, "ss");

const customers = [];
for (let id = 1; id <= CUSTOMER_COUNT; id++) {
  const firstName = pick(firstNames);
  const lastName = pick(lastNames);
  customers.push({
    customerId: id,
    firstName: firstName,
    lastName: lastName,
    email: `${umlaut(firstName)}.${umlaut(lastName)}${id}@example.com`
  });
}

const items = [];
for (let id = 1; id <= ITEM_COUNT; id++) {
  const adjective = pick(adjectives);
  const product = pick(products);
  items.push({
    itemId: id,
    name: `${product} ${pick(models)} ${randInt(100, 999)}`,
    description: `${adjective} ${product} ${pick(features)}`,
    price: (randInt(100, 100000) / 100).toFixed(2)      // 1.00 – 1000.00 als Text für NumberDecimal
  });
}

// ---------- Orders erzeugen und einfügen ----------
db = db.getSiblingDB(DB_NAME);
db.orders.drop();
db.createCollection("orders");

print(`Erzeuge ${ORDER_COUNT} Orders (${CUSTOMER_COUNT} Customers, ${ITEM_COUNT} Items) in ${DB_NAME}.orders ...`);

let batch = [];
for (let i = 0; i < ORDER_COUNT; i++) {
  // 1–5 verschiedene Items pro Order
  const itemCount = randInt(1, 5);
  const chosen = new Set();
  while (chosen.size < itemCount) chosen.add(randInt(0, ITEM_COUNT - 1));

  const timestamp = DATE_FROM + Math.floor(random() * (DATE_TO - DATE_FROM) / 1000) * 1000;   // auf Sekunden genau
  const c = pick(customers);

  batch.push({
    orderDate: new Date(timestamp),
    customer: {
      customerId: c.customerId,
      firstName: c.firstName,
      lastName: c.lastName,
      email: c.email
    },
    items: [...chosen].map((idx) => ({
      itemId: items[idx].itemId,
      name: items[idx].name,
      description: items[idx].description,
      price: NumberDecimal(items[idx].price)
    }))
  });

  if (batch.length === BATCH_SIZE) {
    db.orders.insertMany(batch, { ordered: false });
    batch = [];
  }
}
if (batch.length > 0) db.orders.insertMany(batch, { ordered: false });

print(`Fertig: ${db.orders.countDocuments()} Dokumente in ${DB_NAME}.orders`);
printjson(db.orders.findOne());
