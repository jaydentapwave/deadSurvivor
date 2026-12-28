const fs = require("node:fs");
const path = require("node:path");
const art = "Assets/Game/03.Resources/Art/AIGenerated/Resources/Art/";
const out = "output/direction/forest-props-1228";
const src = name => fs.readFileSync(path.join(__dirname,name),"utf8");
const png = name => "data:image/png;base64,"+fs.readFileSync(art+name+".png").toString("base64");
const maps = ["","_brook","_shrine","_camp","_mine"].map(s=>png("ForestCast/fp_road"+s));
const sheets = ["motion_courier","motion_gatherer","motion_guide","motion_porter",
    "foe_marten","foe_mantis","foe_pangolin","foe_toad","foe_rail"].map(s=>png("ForestMotion/"+s));
fs.mkdirSync(out,{recursive:true});
fs.writeFileSync(path.join(out,"index.html"),src("gallery.html")
    .replace("/*SCENES*/",()=>src("scenes.js"))
    .replace("/*PLAYER*/",()=>src("player.js"))
    .replace("__ART__",()=>JSON.stringify({maps,sheets})));
