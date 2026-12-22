const token = document.querySelector('input[name="__RequestVerificationToken"]').value;

const MAX_VISIBLE_ENTRANTS = 200;

const statusBox = document.getElementById("lotteryStatus");
const statusText = document.getElementById("statusText");
const startControls = document.getElementById("startControls");
const openControls = document.getElementById("openControls");
const startSelect = document.getElementById("startSelect");
const startButton = document.getElementById("startLottery");
const closeButton = document.getElementById("closeEntries");
const drawButton = document.getElementById("drawNow");
const cancelButton = document.getElementById("cancelLottery");
const errorBox = document.getElementById("lotteryError");
const entrantsBox = document.getElementById("entrants");
const entrantList = document.getElementById("entrantList");
const entrantCount = document.getElementById("entrantCount");
const entrantsEmpty = document.getElementById("entrantsEmpty");
const entrantsMore = document.getElementById("entrantsMore");
const idleHint = document.getElementById("idleHint");
const form = document.getElementById("lotteryForm");
const tabKey = "lotteryAdminTab";

let state = window.initialLotteryState || { status: "idle" };
let entries = window.initialLotteryEntries || [];
let entryBuffer = null;
let tickHandle = null;
let formDirty = false;

function showError(message) {
    errorBox.textContent = message || "";
    errorBox.hidden = !message;
}

async function post(handler, params) {
    const response = await fetch(`?handler=${handler}`, {
        method: "POST",
        headers: {
            "Content-Type": "application/x-www-form-urlencoded",
            "RequestVerificationToken": token
        },
        body: new URLSearchParams(params || {}).toString()
    });

    if (!response.ok) {
        return { success: false, error: "Nie udało się wykonać akcji. Spróbuj ponownie." };
    }

    return response.json();
}

async function run(handler, params, reload) {
    showError("");

    const result = await post(handler, params);

    if (!result.success) {
        showError(result.error);
        return false;
    }

    if (reload) {
        location.reload();
    }

    return true;
}

function formatTime(totalSeconds) {
    const minutes = Math.floor(totalSeconds / 60);
    const seconds = totalSeconds % 60;

    return `${String(minutes).padStart(2, "0")}:${String(seconds).padStart(2, "0")}`;
}

function remainingSeconds() {
    if (!state.endsAt) {
        return null;
    }

    return Math.max(0, Math.ceil((new Date(state.endsAt).getTime() - Date.now()) / 1000));
}

function renderStatus() {
    const open = state.status === "open";

    statusBox.dataset.status = state.status;
    startControls.hidden = open;
    openControls.hidden = !open;
    entrantsBox.hidden = !open;
    idleHint.hidden = open;

    document.querySelectorAll(".redraw-btn").forEach(button => {
        button.disabled = open;
        button.title = open ? "Najpierw zakończ trwające losowanie." : "";
    });

    if (!open) {
        statusText.textContent = "Nie trwa żadne losowanie.";
        return;
    }

    closeButton.hidden = state.entriesClosed === true;

    if (state.entriesClosed) {
        statusText.textContent = `Zapisy zamknięte „${state.name}”: zapisanych ${state.entries}. Kliknij Losuj teraz.`;
        return;
    }

    const remaining = remainingSeconds();
    const time = remaining === null ? "bez limitu czasu" : `zostało ${formatTime(remaining)}`;

    statusText.textContent = `Trwa „${state.name}”: ${state.command}, ${time}`;
}

function createChip(entry, isNewest) {
    const item = document.createElement("li");
    item.className = "entrant" + (isNewest ? " entrant-new" : "");

    const name = document.createElement("span");
    name.className = "entrant-name";
    name.textContent = entry.name;
    item.appendChild(name);

    if (entry.isSubscriber) {
        const tag = document.createElement("span");
        tag.className = "entrant-sub";
        tag.textContent = `sub x${entry.weight}`;
        item.appendChild(tag);
    }

    return item;
}

function renderEntrants(highlightNewest) {
    const visible = entries.slice(-MAX_VISIBLE_ENTRANTS).reverse();

    entrantList.replaceChildren(...visible.map((entry, index) =>
        createChip(entry, highlightNewest && index === 0)));

    const total = Math.max(state.entries || 0, entries.length);

    entrantCount.textContent = total;
    entrantsEmpty.hidden = total > 0;
    entrantsMore.hidden = entries.length <= MAX_VISIBLE_ENTRANTS;
    entrantsMore.textContent = `i ${entries.length - MAX_VISIBLE_ENTRANTS} wcześniejszych`;
}

async function loadEntries() {
    entryBuffer = [];

    try {
        const response = await fetch("?handler=Entries");

        if (response.ok) {
            const loaded = await response.json();
            const known = new Set(loaded.map(entry => entry.name));

            entries = loaded.concat(entryBuffer.filter(entry => !known.has(entry.name)));
        }
    } finally {
        entryBuffer = null;
    }

    renderEntrants(false);
}

function applyState(next) {
    const previous = state;

    state = next;

    clearInterval(tickHandle);
    tickHandle = null;

    if (state.status === "open" && state.endsAt && !state.entriesClosed) {
        tickHandle = setInterval(renderStatus, 500);
    }

    renderStatus();

    if (state.status === "open" && previous.status !== "open") {
        entries = [];
        renderEntrants(false);
        loadEntries();
    } else if (state.status === "open") {
        renderEntrants(false);
    }

    if (previous.status === "open" && state.status !== "open" && !formDirty) {
        setTimeout(() => location.reload(), 600);
    }
}

function applyEntry(entry, total) {
    if (state.status !== "open") {
        return;
    }

    state.entries = total;

    if (entryBuffer !== null) {
        entryBuffer.push(entry);
    }

    if (!entries.some(existing => existing.name === entry.name)) {
        entries.push(entry);
    }

    renderEntrants(true);
}

document.querySelectorAll("#pane-manage .lottery-table tbody tr[data-id]").forEach(row => {
    row.addEventListener("click", async event => {
        const button = event.target.closest("button[data-action]");

        if (!button) {
            return;
        }

        const id = row.dataset.id;

        if (button.dataset.action === "default") {
            await run("SetDefault", { id }, true);
        } else if (button.dataset.action === "delete") {
            if (confirm(`Usunąć losowanie „${row.dataset.name}”?`)) {
                await run("Delete", { id }, true);
            }
        } else if (button.dataset.action === "edit") {
            fillForm(row.dataset);
        }
    });
});

document.querySelectorAll(".redraw-btn").forEach(button => {
    button.addEventListener("click", async () => {
        const message = `Wylosować ponownie zwycięzców losowania „${button.dataset.name}” spośród tych samych zapisanych? ` +
            "Nowy wynik zostanie ogłoszony na czacie, a poprzedni pozostanie w historii.";

        if (confirm(message)) {
            await run("Redraw", { id: button.dataset.id }, true);
        }
    });
});

function fillForm(data) {
    document.getElementById("formTitle").textContent = "Edycja losowania";
    document.getElementById("lotteryId").value = data.id;
    document.getElementById("lotteryNameInput").value = data.name;
    document.getElementById("lotteryCommandInput").value = data.command;
    document.getElementById("lotteryMultiplier").value = data.multiplier;
    document.getElementById("lotteryWinners").value = data.winners;
    document.getElementById("lotteryTimer").value = data.timer;
    document.getElementById("lotteryIsDefault").checked = data.default === "true";
    formDirty = false;
    form.scrollIntoView({ behavior: "smooth", block: "center" });
}

function resetForm() {
    document.getElementById("formTitle").textContent = "Nowe losowanie";
    document.getElementById("lotteryId").value = "0";
    document.getElementById("lotteryNameInput").value = "";
    document.getElementById("lotteryCommandInput").value = "!ticket";
    document.getElementById("lotteryMultiplier").value = "5";
    document.getElementById("lotteryWinners").value = "1";
    document.getElementById("lotteryTimer").value = "0";
    document.getElementById("lotteryIsDefault").checked = false;
    formDirty = false;
}

form.addEventListener("input", () => {
    formDirty = true;
});

document.getElementById("resetForm").addEventListener("click", resetForm);

form.addEventListener("submit", async event => {
    event.preventDefault();

    await run("Save", {
        id: document.getElementById("lotteryId").value,
        name: document.getElementById("lotteryNameInput").value,
        command: document.getElementById("lotteryCommandInput").value,
        subscriberMultiplier: document.getElementById("lotteryMultiplier").value,
        winnerCount: document.getElementById("lotteryWinners").value,
        timerSeconds: document.getElementById("lotteryTimer").value,
        isDefault: document.getElementById("lotteryIsDefault").checked
    }, true);
});

startButton.addEventListener("click", () => run("Start", { id: startSelect.value }, false));
closeButton.addEventListener("click", () => run("CloseEntries", {}, false));
drawButton.addEventListener("click", () => run("Draw", {}, false));
cancelButton.addEventListener("click", () => run("Cancel", {}, false));

document.querySelectorAll('button[data-bs-toggle="tab"]').forEach(tab => {
    tab.addEventListener("shown.bs.tab", () => sessionStorage.setItem(tabKey, tab.id));
});

const savedTab = sessionStorage.getItem(tabKey);

if (savedTab && savedTab !== "tab-active") {
    document.getElementById(savedTab)?.click();
}

const connection =
    new signalR.HubConnectionBuilder()
        .withUrl("/bingoHub")
        .withAutomaticReconnect({
            nextRetryDelayInMilliseconds: ctx =>
                Math.min(30000, 1000 * (ctx.previousRetryCount + 1))
        })
        .build();

connection.on("LotteryUpdated", applyState);
connection.on("LotteryEntryAdded", applyEntry);

connection.onreconnected(async () => {
    const response = await fetch("?handler=State");

    if (response.ok) {
        const fresh = await response.json();

        if (fresh.status === "open") {
            state = { ...fresh };
            renderStatus();
            await loadEntries();
        } else {
            applyState(fresh);
        }
    }
});

function startConnection() {
    connection.start().catch(() => setTimeout(startConnection, 5000));
}

startConnection();
applyState(state);
renderEntrants(false);

const appearanceForm = document.getElementById("appearanceForm");
const appearancePreview = document.getElementById("appearancePreview");
const appearanceError = document.getElementById("appearanceError");
const stubOpacityInput = document.getElementById("apStubOpacity");
const stubOpacityValue = document.getElementById("apStubOpacityValue");

const appearanceFields = {
    ticketColor: "apTicketColor",
    ticketColorEnd: "apTicketColorEnd",
    winnerColor: "apWinnerColor",
    winnerColorEnd: "apWinnerColorEnd",
    textColor: "apTextColor",
    stubColor: "apStubColor"
};

function toRgba(hex, alpha) {
    const red = parseInt(hex.slice(1, 3), 16);
    const green = parseInt(hex.slice(3, 5), 16);
    const blue = parseInt(hex.slice(5, 7), 16);
    return `rgba(${red}, ${green}, ${blue}, ${alpha})`;
}

function readAppearance() {
    const values = {};

    Object.entries(appearanceFields).forEach(([key, id]) => {
        values[key] = document.getElementById(id).value;
    });

    values.stubOpacity = stubOpacityInput.value;

    return values;
}

function renderAppearancePreview() {
    const values = readAppearance();
    const style = appearancePreview.style;

    stubOpacityValue.textContent = values.stubOpacity;
    style.setProperty("--ticket-start", values.ticketColor);
    style.setProperty("--ticket-end", values.ticketColorEnd);
    style.setProperty("--winner-start", values.winnerColor);
    style.setProperty("--winner-end", values.winnerColorEnd);
    style.setProperty("--lottery-text", values.textColor);
    style.setProperty("--stub-bg", toRgba(values.stubColor, Number(values.stubOpacity) / 100));
    style.setProperty("--stub-border", toRgba(values.textColor, 0.38));
    style.setProperty("--ticket-glow", toRgba(values.ticketColor, 0.65));
    style.setProperty("--winner-glow", toRgba(values.winnerColor, 0.6));
}

function showAppearanceError(message) {
    appearanceError.textContent = message || "";
    appearanceError.hidden = !message;
}

appearanceForm.addEventListener("input", renderAppearancePreview);

appearanceForm.addEventListener("submit", async event => {
    event.preventDefault();
    showAppearanceError("");

    const result = await post("SaveAppearance", readAppearance());

    if (!result.success) {
        showAppearanceError(result.error);
        return;
    }

    const button = appearanceForm.querySelector('button[type="submit"]');
    button.textContent = "Zapisano";
    setTimeout(() => { button.textContent = "Zapisz wygląd"; }, 1500);
});

document.getElementById("resetAppearance").addEventListener("click", async () => {
    showAppearanceError("");

    const result = await post("ResetAppearance", {});

    if (!result.success) {
        showAppearanceError(result.error);
        return;
    }

    location.reload();
});

renderAppearancePreview();
