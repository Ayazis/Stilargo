export const scans = ['wooden_crate_01','wine_barrel_01','planter_box_01','planter_pot_clay'];

// Metres per UV tile. Omit for assets with authored UVs.
export const surfaces = {
    ...Object.fromEntries(['ScanBed','ScanNightstand','ScanTable','ScanChair','ScanCooker','ScanToolbox']
        .map(sheet=>[sheet,{sheet}])),
    OldBrick:{sheet:'brick_4',metres:2.5,color:0xdfb297},
    OldBrickDark:{sheet:'brick_4',metres:2.5,color:0xb28972},
    OldBrickPale:{sheet:'brick_4',metres:2.5,color:0xe9cec1},
    WallCut:{sheet:'rock_pitted_mossy',metres:2,color:0xb6a595},
    RoomPaintFront:{sheet:'damaged_plaster',metres:3,color:0xc9d2c0},
    RoomPaintBack:{sheet:'damaged_plaster',metres:3,color:0xe5d6b7},
    PlasterEdge:{sheet:'damaged_plaster',metres:2,color:0xdbccba},
    GreyBoards:{sheet:'grey_boards',metres:2.9,color:0xd9bf9f},
    GreyBoardsDark:{sheet:'grey_boards',metres:2.9,color:0xaf8b6a},
    GreyWood:{sheet:'weathered_brown_planks',metres:1.9,color:0xd2c2a8},
    GreyWoodDark:{sheet:'weathered_brown_planks',metres:1.9,color:0x9e886e},
    RotWood:{sheet:'weathered_brown_planks',metres:2.6,color:0xbfa382},
    RustedMetal:{sheet:'rusty_metal_04',metres:1.2,color:0xbcaaa3},
    DoorPaint:{sheet:'green_rough_planks',metres:2.2,color:0xc4cdaf},
    DoorRaw:{sheet:'weathered_brown_planks',metres:1.7,color:0xac9379},
    PartyWall: {sheet:'damaged_plaster',metres:5.6,color:0xe8cda7},
    Ashlar: {sheet:'brick_moss_001',metres:2.7,color:0xbbbeb9},
    Stone: {sheet:'rock_pitted_mossy',metres:2.1,color:0xcec6b8},
    StoneDark: {sheet:'rock_pitted_mossy',metres:2.6,color:0x9f9e96},
    StoneGrime: {sheet:'rock_pitted_mossy',metres:1.9,color:0x86867a},
    Mortar: {sheet:'damaged_plaster',metres:1.2,color:0x80766b},
    Cobble: {sheet:'cobblestone_pavement',metres:3.3,color:0xe9e6d9},
    Paving: {sheet:'cobblestone_pavement',color:0xd9d3c7},
    Moss: {sheet:'rock_pitted_mossy',metres:0.6,color:0x818854},
    Iron: {sheet:'rusty_metal_04',metres:1.5,color:0x6a6964},
    Wood: {sheet:'weathered_brown_planks',metres:1.5,color:0xb5a28a},
    Timber: {sheet:'weathered_brown_planks',metres:1.6,color:0xf2e5cc},
    BoatPaint: {sheet:'weathered_brown_planks',metres:1.5,color:0x77c8c0},
    Bark: {sheet:'bark_platanus',metres:1.6,color:0xddd9cb},
    BarkDark: {sheet:'bark_platanus',metres:1.4,color:0xbba998},
    PlantPink: {sheet:'periwinkle_plant'},
    PlantRed: {sheet:'periwinkle_plant_red'},
    IvyStem: {sheet:'bark_platanus',metres:0.6,color:0xa89b71},
    IvyMass: {sheet:'ivy_mass'}
};

export const cards = {
    PlaneLeafCard: {sheet:'plane_leaf_cards',color:0xd8dec4},
    LeafCard: {sheet:'leaf_cards',color:0xbac892},
    LeafCardLight: {sheet:'leaf_cards',color:0xdce3aa},
    IvyLeaf: {sheet:'ivy_cards',color:0xd8dbb5},
    WeedFern: {sheet:'fern_02',color:0xc2cb98},
    WeedGrass: {sheet:'grass_medium_02',color:0x95ac72},
    WeedBramble: {sheet:'bramble_cards',color:0xbcc89b}
};
