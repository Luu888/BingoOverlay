const token = document.querySelector('input[name="__RequestVerificationToken"]').value;

document.querySelectorAll(".tile").forEach(button => {
    button.addEventListener("click", async () => {
        const id = button.dataset.id;
        const response = await fetch(`/Admin?handler=Toggle&id=${id}`, {
            method: "POST",
            headers: {
                "RequestVerificationToken": token
            }
        });
        if (!response.ok) {
            console.error("Toggle error", response.status);
        }
    });
});


document.querySelectorAll(".save-text").forEach(button => {
    button.addEventListener("click", async () => {
        const id = button.dataset.id;
        const input = document.querySelector(`.tile-text[data-id='${id}']`);
        const text = input.value;
        const response = await fetch(`/Admin?handler=UpdateText`, {
            method: "POST",
            headers: {
                "Content-Type":
                    "application/x-www-form-urlencoded",
                "RequestVerificationToken": token
            },
            body: `id=${id}&text=${encodeURIComponent(text)}`
        });

        if (!response.ok) {
            console.error("Update text error", response.status);
        }
    });
});


// Aktywna zakładka zostaje w adresie, żeby przeżyła przeładowanie strony.
document.querySelectorAll("[data-tab]").forEach(button => {
    button.addEventListener("shown.bs.tab", () => {
        history.replaceState(null, "", `?tab=${button.dataset.tab}`);
    });
});


const preview = document.querySelector(".appearance-preview");

document.querySelectorAll("[data-var]").forEach(input => {
    const apply = () => preview.style.setProperty(
        input.dataset.var,
        input.value + (input.dataset.unit ?? ""));

    input.addEventListener("input", apply);
    apply();
});


const connection = new signalR.HubConnectionBuilder()
    .withUrl("/bingoHub")
    // Ponawiaj bez końca (np. aplikacja zrestartowana po aktualizacji).
    .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: ctx =>
            Math.min(30000, 1000 * (ctx.previousRetryCount + 1))
    })
    .build();

// Po powrocie połączenia odśwież stronę, żeby stan planszy był aktualny.
connection.onreconnected(() => location.reload());

connection.on("BoardReset", function () {
    document.querySelectorAll(".tile").forEach(tile => tile.classList.remove("done"));
});

// Przenosimy istniejące elementy, więc kliknięcia i niezapisany tekst zostają.
connection.on("BoardShuffled", function (tiles) {
    const board = document.querySelector(".bingo");

    tiles.forEach(({ id, position, completed }) => {
        const tile = board.querySelector(`.tile[data-id='${id}']`);
        if (!tile) {
            return;
        }

        tile.querySelector(".tile-number").textContent = position;
        tile.classList.toggle("done", completed);
        board.appendChild(tile.closest(".tile-wrapper"));
    });
});

connection.on("TileUpdated", function (id, completed) {
    const tile = document.querySelector(`.tile[data-id='${id}']`);
    if (tile) {
        tile.classList.toggle("done", completed);
    }
});

connection.on("TileTextUpdated", function (id, text) {
    const label = document.querySelector(`.tile[data-id='${id}'] .tile-label`);
    const input = document.querySelector(`.tile-text[data-id='${id}']`);

    if (label) {
        label.innerText = text;
    }

    if (input) {
        input.value = text;
    }

});

function startConnection() {
    connection.start()
        .then(() => console.log("SignalR connected"))
        .catch(err => {
            console.error(err);
            setTimeout(startConnection, 5000);
        });
}

startConnection();
