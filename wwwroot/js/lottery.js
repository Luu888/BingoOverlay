const FINISHED_VISIBLE_MS = 30000;

const stage = document.getElementById("lotteryStage");
const openTicket = document.getElementById("openTicket");
const nameElement = document.getElementById("lotteryName");
const commandElement = document.getElementById("lotteryCommand");
const timeElement = document.getElementById("lotteryTime");
const entriesElement = document.getElementById("lotteryEntries");
const winnersElement = document.getElementById("lotteryWinners");

let state = { status: "idle" };
let tickHandle = null;
let hideHandle = null;

const connection =
    new signalR.HubConnectionBuilder()
        .withUrl("/bingoHub")
        .withAutomaticReconnect({
            nextRetryDelayInMilliseconds: ctx =>
                Math.min(30000, 1000 * (ctx.previousRetryCount + 1))
        })
        .build();

connection.onreconnected(() => location.reload());

connection.on("LotteryUpdated", function (data) {
    applyState(data);
});

connection.on("LotteryAppearanceUpdated", function (variables) {
    Object.entries(variables).forEach(([name, value]) => {
        document.documentElement.style.setProperty(name, value);
    });
});

function startConnection() {
    connection.start()
        .then(() => {
            console.log("Lottery SignalR connected");
        })
        .catch(err => {
            console.error(err);
            setTimeout(startConnection, 5000);
        });
}

function formatTime(totalSeconds) {
    const minutes = Math.floor(totalSeconds / 60);
    const seconds = totalSeconds % 60;

    return `${String(minutes).padStart(2, "0")}:${String(seconds).padStart(2, "0")}`;
}

function formatChance(value) {
    return value.toLocaleString("pl-PL", {
        minimumFractionDigits: 1,
        maximumFractionDigits: 1
    });
}

function entriesLabel(count) {
    const lastTwo = count % 100;
    const last = count % 10;

    if (count === 1) {
        return "1 zapisany";
    }

    if (last >= 2 && last <= 4 && !(lastTwo >= 12 && lastTwo <= 14)) {
        return `${count} zapisani`;
    }

    return `${count} zapisanych`;
}

function remainingSeconds() {
    if (!state.endsAt) {
        return null;
    }

    const endsAt = new Date(state.endsAt).getTime();

    return Math.max(0, Math.ceil((endsAt - Date.now()) / 1000));
}

function renderTime() {
    const closed = state.entriesClosed === true;
    const remaining = remainingSeconds();

    timeElement.classList.toggle("is-text", closed);

    if (closed) {
        timeElement.textContent = "Zamknięte";
        return;
    }

    timeElement.textContent = remaining === null ? "∞" : formatTime(remaining);
}

function createTicket(mainClass, mainText, stubValue, stubNote, isWin, index) {
    const shell = document.createElement("div");
    shell.className = "ticket-shell" + (isWin ? " is-win" : "");
    shell.style.setProperty("--i", index);

    const ticket = document.createElement("div");
    ticket.className = "ticket" + (isWin ? " ticket-win" : "");

    const main = document.createElement("div");
    main.className = "ticket-main";

    const text = document.createElement("div");
    text.className = mainClass;
    text.textContent = mainText;
    main.appendChild(text);

    const stub = document.createElement("div");
    stub.className = "ticket-stub";

    const value = document.createElement("div");
    value.className = "stub-value";
    value.textContent = stubValue;
    stub.appendChild(value);

    if (stubNote) {
        const note = document.createElement("div");
        note.className = "stub-note";
        note.textContent = stubNote;
        stub.appendChild(note);
    }

    ticket.appendChild(main);
    ticket.appendChild(stub);
    shell.appendChild(ticket);

    return shell;
}

function renderWinners(winners) {
    winnersElement.replaceChildren();
    winnersElement.classList.toggle("is-dense", winners.length > 3);

    if (winners.length === 0) {
        winnersElement.appendChild(
            createTicket("ticket-winner", "Nikt się nie zapisał", "0", "zapisanych", false, 0));
        return;
    }

    winners.forEach((winner, index) => {
        winnersElement.appendChild(
            createTicket("ticket-winner", winner.name, `${formatChance(winner.chance)}%`, "szansy", true, index));
    });
}

function clearTimers() {
    clearInterval(tickHandle);
    clearTimeout(hideHandle);
    tickHandle = null;
    hideHandle = null;
}

function applyState(next) {
    state = next || { status: "idle" };
    clearTimers();

    if (state.status === "open") {
        stage.dataset.status = "open";
        openTicket.hidden = false;
        winnersElement.replaceChildren();

        nameElement.textContent = state.name;
        commandElement.textContent = state.command;
        entriesElement.textContent = entriesLabel(state.entries);

        renderTime();

        if (state.endsAt && !state.entriesClosed) {
            tickHandle = setInterval(renderTime, 250);
        }

        return;
    }

    if (state.status === "finished") {
        const elapsed = Date.now() - new Date(state.finishedAt).getTime();
        const remaining = FINISHED_VISIBLE_MS - elapsed;

        if (remaining <= 0) {
            applyState(null);
            return;
        }

        stage.dataset.status = "finished";
        openTicket.hidden = true;

        renderWinners(state.winners || []);

        hideHandle = setTimeout(() => applyState(null), remaining);

        return;
    }

    stage.dataset.status = "idle";
    openTicket.hidden = true;
    winnersElement.replaceChildren();
}

applyState(window.initialLottery);
startConnection();
