const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
const byId = id => document.getElementById(id);

const errorBox = byId("wheelError");
const spinButton = byId("spinWheel");
const visibleBox = byId("wheelVisible");
const wheelSelect = byId("wheelSelect");
const renameInput = byId("renameInput");
const deleteButton = byId("deleteWheel");
const itemList = byId("itemList");
const itemInput = byId("itemInput");
const lookForm = byId("lookForm");

let state = window.initialWheelState;
let renderedWheelId = null;
let renderedName = null;

function showError(message) {
    errorBox.textContent = message || "";
    errorBox.hidden = !message;
}

async function post(handler, params) {
    showError("");

    try {
        const response = await fetch(`?handler=${handler}`, {
            method: "POST",
            headers: { "RequestVerificationToken": token },
            body: new URLSearchParams(params || {})
        });

        const result = response.ok ? await response.json() : { success: false };

        if (!result.success) {
            showError(result.error || "Nie udało się wykonać akcji. Spróbuj ponownie.");
        }

        return result.success;
    } catch {
        showError("Brak połączenia z aplikacją. Sprawdź, czy BingoOverlay działa.");
        return false;
    }
}

async function loadHistory() {
    const response = await fetch("?handler=History");

    if (!response.ok) {
        return;
    }

    const rows = (await response.json()).map(spin => {
        const row = document.createElement("tr");

        [spin.date, spin.wheel, spin.result].forEach(value => {
            row.insertCell().textContent = value;
        });

        return row;
    });

    if (rows.length === 0) {
        const row = document.createElement("tr");
        const cell = row.insertCell();
        cell.colSpan = 3;
        cell.textContent = "Brak wyników. Pojawią się po pierwszym zakręceniu kołem.";
        rows.push(row);
    }

    byId("historyBody").replaceChildren(...rows);
}

const winnerDialog = byId("winnerDialog");
let drawn = null;

function askAboutWinner(spin) {
    drawn = spin;

    const value = spin.items[spin.winnerIndex];
    const copies = spin.items.filter(item => item === value).length;

    byId("winnerWheel").textContent = `Wygrywa na kole „${spin.wheelName}”`;
    byId("winnerName").textContent = value;
    byId("winnerError").hidden = true;
    byId("winnerRemoveAll").hidden = copies < 2;
    byId("winnerRemoveAll").textContent = `Usuń wszystkie takie (${copies})`;

    if (!winnerDialog.open) {
        winnerDialog.showModal();
    }
}

// Okno zamyka się dopiero po udanej akcji; błąd pokazujemy w nim samym.
async function decide(handler, params) {
    if (await post(handler, params)) {
        winnerDialog.close();
    } else {
        byId("winnerError").textContent = errorBox.textContent;
        byId("winnerError").hidden = false;
    }
}

byId("winnerReroll").addEventListener("click", () => decide("Spin", { name: drawn.wheelName }));
byId("winnerRemove").addEventListener("click", () => decide("RemoveItem", { id: drawn.winnerItemId }));
byId("winnerRemoveAll").addEventListener("click", () =>
    decide("RemoveValue", { wheelId: drawn.wheelId, value: drawn.items[drawn.winnerIndex] }));
byId("winnerKeep").addEventListener("click", () => winnerDialog.close());

let wasSpinning = false;

const liveWheel = createWheelView(byId("liveWheel"), window.initialWheelAppearance, {
    onPhase: (phase, spin) => {
        spinButton.disabled = phase === "spinning" || state.items.length < 2;
        spinButton.textContent = phase === "spinning" ? "Koło się kręci…" : "Zakręć kołem";

        if (wasSpinning && phase === "result") {
            loadHistory();
            askAboutWinner(spin);
        } else if (phase === "spinning") {
            // Nowe zakręcenie (np. z czatu) unieważnia poprzednie pytanie.
            winnerDialog?.close();
        }

        wasSpinning = phase === "spinning";
    }
});

const previewWheel = createWheelView(byId("previewWheel"), window.initialWheelAppearance);

function render(next) {
    state = next;

    wheelSelect.replaceChildren(...state.wheels.map(wheel =>
        new Option(`${wheel.name} (pola: ${wheel.itemCount})`, wheel.id, false, wheel.id === state.activeId)));

    // Nie nadpisujemy pola z nazwą, gdy zmieniły się tylko pola koła.
    if (renderedWheelId !== state.activeId || renderedName !== state.name) {
        renameInput.value = state.name;
        renderedWheelId = state.activeId;
        renderedName = state.name;
    }

    deleteButton.disabled = state.wheels.length < 2;
    visibleBox.checked = state.visible;
    byId("itemCount").textContent = state.items.length;
    byId("itemsEmpty").hidden = state.items.length > 0;

    itemList.replaceChildren(...state.items.map(item => {
        const row = document.createElement("li");
        const text = document.createElement("span");
        text.textContent = item.text;

        const remove = document.createElement("button");
        remove.type = "button";
        remove.className = "btn btn-sm btn-outline-danger";
        remove.textContent = "Usuń";
        remove.setAttribute("aria-label", `Usuń pole ${item.text}`);
        remove.addEventListener("click", () => post("RemoveItem", { id: item.id }));

        row.append(text, remove);
        return row;
    }));

    liveWheel.applyState(state);
    previewWheel.applyState({ ...state, spin: null });
    spinButton.disabled = byId("liveWheel").dataset.phase === "spinning" || state.items.length < 2;
}

async function reloadState() {
    const response = await fetch("?handler=State");

    if (response.ok) {
        render(await response.json());
        loadHistory();
    }
}

spinButton.addEventListener("click", () => post("Spin"));
visibleBox.addEventListener("change", () => post("SetVisible", { visible: visibleBox.checked }));
byId("wheelAnnounce").addEventListener("change", async event => {
    const box = event.target;

    // Gdy zapis się nie uda, przełącznik wraca do poprzedniej pozycji.
    if (!await post("SetAnnounce", { announce: box.checked })) {
        box.checked = !box.checked;
    }
});
wheelSelect.addEventListener("change",() => post("Select", { id: wheelSelect.value }));

deleteButton.addEventListener("click", () => {
    if (confirm(`Usunąć koło „${state.name}” razem z polami? Historia wyników zostanie.`)) {
        post("Delete", { id: state.activeId });
    }
});

byId("renameForm").addEventListener("submit", event => {
    event.preventDefault();
    post("Rename", { id: state.activeId, name: renameInput.value });
});

byId("createForm").addEventListener("submit", async event => {
    event.preventDefault();

    if (await post("Create", { name: byId("createInput").value })) {
        byId("createInput").value = "";
    }
});

byId("itemForm").addEventListener("submit", async event => {
    event.preventDefault();

    if (await post("AddItems", { id: state.activeId, text: itemInput.value })) {
        itemInput.value = "";
    }
});

// Enter dodaje pole, Shift+Enter robi nową linię.
itemInput.addEventListener("keydown", event => {
    if (event.key === "Enter" && !event.shiftKey) {
        event.preventDefault();
        byId("itemForm").requestSubmit();
    }
});

// Koło z nagród: lista nagród -> nieukończone wykupienia -> koło.
const loadRewardsButton = byId("loadRewards");
const rewardSelect = byId("rewardSelect");
const loadRedemptionsButton = byId("loadRedemptions");
const rewardStatus = byId("rewardStatus");
const rewardForm = byId("rewardForm");

async function fetchTwitch(query, button, pending) {
    button.disabled = true;
    rewardStatus.textContent = pending;
    showError("");

    try {
        const response = await fetch(`?handler=${query}`);
        const data = response.ok ? await response.json() : { error: "Nie udało się pobrać danych z Twitcha." };

        rewardStatus.textContent = "";

        if (data.error) {
            showError(data.error);
            return null;
        }

        return data;
    } catch {
        rewardStatus.textContent = "";
        showError("Brak połączenia z aplikacją. Sprawdź, czy BingoOverlay działa.");
        return null;
    } finally {
        button.disabled = false;
    }
}

function freeWheelName(title) {
    const taken = new Set(state.wheels.map(wheel => wheel.name.toLowerCase()));
    let name = title.slice(0, 50);

    for (let number = 2; taken.has(name.toLowerCase()); number++) {
        name = `${title.slice(0, 44)} (${number})`;
    }

    return name;
}

loadRewardsButton.addEventListener("click", async () => {
    rewardForm.hidden = true;

    const data = await fetchTwitch("Rewards", loadRewardsButton, "Pobieram nagrody…");

    if (!data) {
        return;
    }

    rewardSelect.replaceChildren(...data.rewards.map(reward =>
        new Option(`${reward.title} (${reward.cost} pkt)`, reward.id)));
    data.rewards.forEach((reward, index) => {
        rewardSelect.options[index].dataset.title = reward.title;
    });
    byId("rewardStep").hidden = data.rewards.length === 0;
    rewardStatus.textContent = data.rewards.length === 0 ? "Na kanale nie ma nagród za punkty." : "";
});

rewardSelect.addEventListener("change", () => {
    rewardForm.hidden = true;
    rewardStatus.textContent = "";
});

loadRedemptionsButton.addEventListener("click", async () => {
    const reward = rewardSelect.selectedOptions[0];

    rewardForm.hidden = true;
    rewardSelect.disabled = true;

    const data = await fetchTwitch(
        `Redemptions&rewardId=${encodeURIComponent(reward.value)}`, loadRedemptionsButton, "Wczytuję wykupienia…");

    rewardSelect.disabled = false;

    if (!data) {
        return;
    }

    if (data.names.length === 0) {
        rewardStatus.textContent = "Ta nagroda nie ma nieukończonych wykupień.";
        return;
    }

    byId("rewardNames").value = data.names.join("\n");
    byId("rewardWheelName").value = freeWheelName(reward.dataset.title);
    rewardStatus.textContent =
        `Wykupienia: ${data.names.length}, osoby: ${new Set(data.names).size}. Kto wykupił więcej razy, ma większą szansę.`;
    rewardForm.hidden = false;
});

rewardForm.addEventListener("submit", async event => {
    event.preventDefault();

    const name = byId("rewardWheelName").value;

    if (await post("CreateFromList", { name, text: byId("rewardNames").value })) {
        rewardForm.hidden = true;
        rewardStatus.textContent = `Koło „${name.trim()}” jest gotowe i wybrane.`;
    }
});

function readLook() {
    const values = Object.fromEntries(new FormData(lookForm));

    values.size = Number(values.size);
    values.spinSeconds = Number(values.spinSeconds);

    return values;
}

function writeLook(appearance) {
    lookForm.querySelectorAll("input[name]").forEach(input => {
        input.value = appearance[input.name];
    });
    previewLook();
}

function previewLook() {
    const values = readLook();

    lookForm.querySelectorAll("[data-value]").forEach(label => {
        label.textContent = values[label.dataset.value];
    });
    previewWheel.setAppearance(values);
}

lookForm.addEventListener("input", previewLook);

lookForm.addEventListener("submit", async event => {
    event.preventDefault();

    if (await post("SaveAppearance", readLook())) {
        const button = lookForm.querySelector('button[type="submit"]');
        button.textContent = "Zapisano";
        setTimeout(() => { button.textContent = "Zapisz wygląd"; }, 1500);
    }
});

byId("resetLook").addEventListener("click", () => post("ResetAppearance"));

connectWheelHub({
    WheelUpdated: render,
    WheelAppearanceUpdated: appearance => {
        liveWheel.setAppearance(appearance);
        writeLook(appearance);
    }
}, reloadState);

render(state);
loadHistory();
