const connection =
    new signalR.HubConnectionBuilder()
        .withUrl("/bingoHub")
        // Ponawiaj bez końca (np. aplikacja zrestartowana po aktualizacji),
        // żeby nakładka w OBS wróciła sama bez ręcznego odświeżania.
        .withAutomaticReconnect({
            nextRetryDelayInMilliseconds: ctx =>
                Math.min(30000, 1000 * (ctx.previousRetryCount + 1))
        })
        .build();

// Po powrocie połączenia odśwież stronę, żeby stan planszy był aktualny.
connection.onreconnected(() => location.reload());
function playSound(id) {

    const audio = document.getElementById(id);

    if (audio) {
        audio.currentTime = 0;
        audio.play()
            .catch(err => {
                console.log("Audio blocked:", err);
            });
    }
}

connection.on(
    "TileUpdated",
    function (id, completed) {

        const tile =
            document.querySelector(
                `[data-id='${id}']`
            );


        if (tile) {

            tile.classList.toggle(
                "done",
                completed
            );


            if (completed) {
                playSound("tileSound");
            }

        }
    });


connection.on(
    "PlayMessageSound",
    function (url, volume) {
        const audio = new Audio(url);
        audio.volume = volume / 100;
        audio.play()
            .catch(err => {
                console.log("Audio blocked:", err);
            });
    });

connection.on(
    "TileTextUpdated",
    function (id, text) {

        const tile =
            document.querySelector(
                `[data-id='${id}']`
            );

        if (tile) {
            const textElement =
                tile.querySelector(".tile-text");

            if (textElement) {
                textElement.innerText = text;
            }
        }
    });


connection.on(
    "BoardReset",
    function () {
        console.log("Bingo reset");


        document
            .querySelectorAll(".tile")
            .forEach(tile => {
                tile.classList.remove("done");
            });
    });

connection.on(
    "AppearanceUpdated",
    function (app) {

        console.log("Nowy wygląd:", app);


        document.documentElement.style
            .setProperty(
                "--tile-start",
                app.tileColor
            );


        document.documentElement.style
            .setProperty(
                "--tile-end",
                app.tileColorEnd
            );


        document.documentElement.style
            .setProperty(
                "--done-start",
                app.completedColor
            );


        document.documentElement.style
            .setProperty(
                "--done-end",
                app.completedColorEnd
            );


        document.documentElement.style
            .setProperty(
                "--tile-text",
                app.textColor
            );

        document.documentElement.style
            .setProperty(
                "--line-color",
                app.lineColor
            );


        document.documentElement.style
            .setProperty(
                "--radius",
                app.borderRadius + "px"
            );


        document.documentElement.style
            .setProperty(
                "--size",
                app.tileSize + "px"
            );

        requestAnimationFrame(drawBingoLines);

    });

connection.on(
    "OverlayVisibilityChanged",
    function (data) {

        console.log("Overlay visibility:", data);


        if (data.visible) {

            document.body.classList.remove(
                "overlay-hidden"
            );

        } else {

            document.body.classList.add(
                "overlay-hidden"
            );

        }

    });

connection.on(
    "BingoAchieved",
    function () {

        console.log("BINGO!");

        playSound("bingoSound");

        document.body.classList.add(
            "bingo-animation"
        );


        setTimeout(() => {

            document.body.classList.remove(
                "bingo-animation"
            );

        }, 5000);

    });

connection.on(
    "BoardShuffled",
    function (tiles) {

        const bingo = document.querySelector(".bingo");

        if (!bingo) {
            return;
        }

        bingo.innerHTML = "";

        tiles.forEach(tile => {

            const element = document.createElement("div");

            element.classList.add("tile");

            if (tile.completed) {
                element.classList.add("done");
            }

            element.dataset.id = tile.id;

            element.innerHTML = `
                <span class="tile-number">
                    ${tile.position}
                </span>

                <span class="tile-text">
                    ${escapeHtml(tile.text)}
                </span>
            `;

            bingo.appendChild(element);
        });

        drawBingoLines();
    });

function startConnection() {
    connection.start()
        .then(() => {
            console.log("SignalR connected");
        })
        .catch(err => {
            console.error(err);
            setTimeout(startConnection, 5000);
        });
}

startConnection();


function escapeHtml(text) {
    const div = document.createElement("div");
    div.textContent = text;
    return div.innerHTML;
}

const BINGO_LINES = (() => {
    const lines = [];
    for (let i = 0; i < 5; i++) {
        lines.push([0, 1, 2, 3, 4].map(j => i * 5 + j));
        lines.push([0, 1, 2, 3, 4].map(j => j * 5 + i));
    }
    lines.push([0, 1, 2, 3, 4].map(i => i * 5 + i));
    lines.push([0, 1, 2, 3, 4].map(i => i * 5 + 4 - i));
    return lines;
})();

function drawBingoLines() {
    const board = document.querySelector(".bingo");
    if (!board) {
        return;
    }

    board.querySelector(".bingo-lines")?.remove();

    const tiles = [...board.querySelectorAll(".tile")];
    if (tiles.length !== 25) {
        return;
    }

    const completed = BINGO_LINES.filter(line =>
        line.every(index => tiles[index].classList.contains("done")));

    if (completed.length === 0) {
        return;
    }

    const ns = "http://www.w3.org/2000/svg";
    const svg = document.createElementNS(ns, "svg");
    svg.classList.add("bingo-lines");
    svg.setAttribute("width", board.scrollWidth);
    svg.setAttribute("height", board.scrollHeight);

    const center = tile => ({
        x: tile.offsetLeft + tile.offsetWidth / 2,
        y: tile.offsetTop + tile.offsetHeight / 2
    });

    completed.forEach(line => {
        const start = center(tiles[line[0]]);
        const end = center(tiles[line[4]]);
        const element = document.createElementNS(ns, "line");
        element.setAttribute("x1", start.x);
        element.setAttribute("y1", start.y);
        element.setAttribute("x2", end.x);
        element.setAttribute("y2", end.y);
        svg.appendChild(element);
    });

    board.appendChild(svg);
}

new MutationObserver(drawBingoLines).observe(
    document.querySelector(".bingo"),
    { subtree: true, attributes: true, attributeFilter: ["class"] });

window.addEventListener("resize", drawBingoLines);
window.addEventListener("load", drawBingoLines);
drawBingoLines();
