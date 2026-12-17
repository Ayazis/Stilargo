"use strict";

const mapPalettes = {
    baseline: {
        land: "#252a22", grid: "#87948025", edge: "#757d5a77", lots: ["#454b32", "#333a2b"],
        quay: "#838977", water: "#293f40", channel: "#47615b", road: "#9a906b",
        buildings: ["#8a8665", "#697155"], viewport: "#eee7a6bb",
        selected: "#e5bd75", friendly: "#ccdfbb", contact: "#e4a181", markerEdge: "#23291f"
    },
    cinematic: {
        land: "#28221c", grid: "#a18a6b22", edge: "#947a555e", lots: ["#493d2d", "#332b23"],
        quay: "#86765e", water: "#2b3938", channel: "#5b6460", road: "#9a896c",
        buildings: ["#948266", "#726b55"], viewport: "#f4d0a6ab",
        selected: "#e8c092", friendly: "#d2d4b8", contact: "#e6a18b", markerEdge: "#281e18"
    },
    military: {
        land: "#12272c", grid: "#78d2d543", edge: "#72a2a27a", lots: ["#24444b", "#1a353d"],
        quay: "#609096", water: "#12202c", channel: "#40778a", road: "#82a9a7",
        buildings: ["#80a3a2", "#507d81"], viewport: "#89e8da",
        selected: "#80e5d2", friendly: "#b4e8d8", contact: "#ffa27b", markerEdge: "#122329"
    },
    cartographic: {
        land: "#e7d8b8", grid: "#5b655443", edge: "#68725a9b", lots: ["#bcbd98", "#d4c9a7"],
        quay: "#617f73", water: "#97bcb2", channel: "#5e8a7f", road: "#86694f",
        buildings: ["#826854", "#a68a69"], viewport: "#9c412b",
        selected: "#9c412b", friendly: "#306656", contact: "#ae4033", markerEdge: "#f1e4c9"
    },
    analogue: {
        land: "#282215", grid: "#cfaa6036", edge: "#c198496f", lots: ["#534523", "#41361d"],
        quay: "#887040", water: "#344137", channel: "#777957", road: "#b49355",
        buildings: ["#bd9955", "#937b49"], viewport: "#f5c46e",
        selected: "#f1b85c", friendly: "#d7d0a5", contact: "#ed9771", markerEdge: "#2c2313"
    },
    contemporary: {
        land: "#252d45", grid: "#b7b6e336", edge: "#949bd079", lots: ["#3d4863", "#303b57"],
        quay: "#8797b0", water: "#283e57", channel: "#698fab", road: "#a3a9c5",
        buildings: ["#a9afd0", "#777fa9"], viewport: "#ddd6ff",
        selected: "#cec6ff", friendly: "#a9decf", contact: "#ffabae", markerEdge: "#232940"
    }
};

function drawMinimap(canvas, { units, contact, cursor, selection }, direction)
{
    const paint = canvas.getContext("2d");
    const { width, height } = canvas;
    const palette = mapPalettes[direction];
    const mapPoint = ([x, y]) => [x * width, y * height];

    function path(points, color, size, fill)
    {
        paint.beginPath();
        points.forEach(([x, y], index) => {
            if (index === 0)
            {
                paint.moveTo(x, y);
                return;
            }
            paint.lineTo(x, y);
        });
        if (fill)
        {
            paint.closePath();
            paint.fillStyle = fill;
            paint.fill();
        }
        paint.lineWidth = size;
        paint.strokeStyle = color;
        paint.stroke();
    }

    paint.fillStyle = palette.land;
    paint.fillRect(0, 0, width, height);
    for (let x = 25; x < width; x += 38)
    {
        path([[x, 0], [x, height]], palette.grid, 1);
    }
    for (let y = 23; y < height; y += 38)
    {
        path([[0, y], [width, y]], palette.grid, 1);
    }
    const parcels = [
        [[0, 0], [156, 0], [132, 62], [44, 80], [0, 65]],
        [[167, 0], [297, 0], [311, 54], [238, 73], [140, 62]],
        [[309, 0], [449, 0], [465, 45], [326, 50]],
        [[471, 0], [520, 0], [520, 43], [480, 38]],
        [[3, 73], [68, 87], [77, 134], [0, 152]],
        [[87, 81], [152, 72], [206, 93], [197, 138], [102, 150]],
        [[231, 82], [308, 66], [326, 141], [225, 148]],
        [[330, 63], [438, 55], [451, 121], [348, 141]],
        [[456, 53], [520, 47], [520, 101], [472, 116]],
        [[0, 222], [103, 200], [165, 211], [176, 276], [0, 276]],
        [[177, 209], [254, 199], [292, 225], [289, 276], [187, 276]],
        [[276, 195], [365, 186], [391, 231], [365, 276], [303, 276], [307, 220]],
        [[378, 184], [488, 164], [520, 171], [520, 276], [378, 276], [408, 229]]
    ];
    parcels.forEach((parcel, index) => path(parcel, palette.edge, 1.5, palette.lots[index % 3 === 0 ? 0 : 1]));
    const canal = [[-14, 190], [102, 167], [208, 164], [336, 156], [450, 138], [535, 117]];
    path(canal, palette.quay, 35);
    path(canal, palette.water, 31);
    path(canal, palette.channel, 1.5);
    const roads = [
        [[138, -7], [119, 52], [73, 82], [89, 152], [86, 207], [101, 281]],
        [[318, -9], [325, 61], [345, 146], [358, 181], [390, 230], [356, 282]],
        [[0, 67], [68, 84], [152, 68], [232, 77], [326, 58], [435, 50], [530, 43]],
        [[-8, 226], [101, 204], [197, 207], [264, 195], [360, 183], [521, 153]]
    ];
    roads.forEach(road => path(road, palette.road, 3));
    for (let index = 0; index < 94; index += 1)
    {
        const x = (index * 97 + 37) % width;
        const y = (index * 57 + 31) % height;
        const bank = 178 - x / 9;
        if (Math.abs(y - bank) < 23)
        {
            continue;
        }
        paint.save();
        paint.translate(x, y);
        paint.rotate(-.16);
        paint.fillStyle = palette.buildings[index % 3 === 0 ? 0 : 1];
        paint.fillRect(0, 0, 6 + index % 11, 4 + index % 7);
        paint.restore();
    }

    const [centerX, centerY] = mapPoint(cursor);
    paint.strokeStyle = palette.viewport;
    paint.lineWidth = 2;
    paint.strokeRect(centerX - 40, centerY - 26, 80, 52);
    units.forEach((unit, index) => {
        const [x, y] = mapPoint(unit.position);
        paint.beginPath();
        paint.arc(x, y, selection === index ? 7 : 5, 0, Math.PI * 2);
        paint.fillStyle = selection === index ? palette.selected : palette.friendly;
        paint.strokeStyle = palette.markerEdge;
        paint.lineWidth = 2;
        paint.fill();
        paint.stroke();
    });
    const [x, y] = mapPoint(contact);
    path([[x, y - 6], [x + 6, y], [x, y + 6], [x - 6, y]], palette.markerEdge, 2, palette.contact);
}
