const token = document.querySelector('input[name="__RequestVerificationToken"]').value;

const statusBox = document.getElementById("lotteryStatus");
const statusText = document.getElementById("statusText");
const drawButton = document.getElementById("drawNow");
const cancelButton = document.getElementById("cancelLottery");
const errorBox = document.getElementById("lotteryError");
const form = document.getElementById("lotteryForm");
const tabKey = "lotteryAdminTab";

let state = window.initialLotteryState || { status: "idle" };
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
    drawButton.disabled = !open;
    cancelButton.disabled = !open;

    if (!open) {
        statusText.textContent = "Nie trwa żadne losowanie.";
        return;
    }

    const remaining = remainingSeconds();
    const time = remaining === null ? "bez limitu czasu" : `zostało ${formatTime(remaining)}`;

    statusText.textContent = `Trwa „${state.name}”: ${state.command}, zapisanych ${state.entries}, ${time}`;
}

function applyState(next) {
    const wasOpen = state.status === "open";

    state = next;

    clearInterval(tickHandle);
    tickHandle = null;

    if (state.status === "open" && state.endsAt) {
        tickHandle = setInterval(renderStatus, 500);
    }

    renderStatus();

    if (wasOpen && state.status !== "open" && !formDirty) {
        setTimeout(() => location.reload(), 600);
    }
}

document.querySelectorAll(".lottery-table tbody tr[data-id]").forEach(row => {
    row.addEventListener("click", async event => {
        const button = event.target.closest("button[data-action]");

        if (!button) {
            return;
        }

        const id = row.dataset.id;

        if (button.dataset.action === "start") {
            await run("Start", { id }, false);
        } else if (button.dataset.action === "default") {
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

drawButton.addEventListener("click", () => run("Draw", {}, false));
cancelButton.addEventListener("click", () => run("Cancel", {}, false));

document.querySelectorAll('button[data-bs-toggle="tab"]').forEach(tab => {
    tab.addEventListener("shown.bs.tab", () => sessionStorage.setItem(tabKey, tab.id));
});

const savedTab = sessionStorage.getItem(tabKey);

if (savedTab) {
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

connection.onreconnected(async () => {
    const response = await fetch("?handler=State");

    if (response.ok) {
        applyState(await response.json());
    }
});

function startConnection() {
    connection.start().catch(() => setTimeout(startConnection, 5000));
}

startConnection();
applyState(state);
