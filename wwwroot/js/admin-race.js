const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
const byId = id => document.getElementById(id);
const errorBox = byId("raceError");
const view = createRaceView(byId("raceStage"), window.initialRaceAppearance);

function showError(message) {
    errorBox.textContent = message || "";
    errorBox.hidden = !message;
}

async function post(handler) {
    showError("");

    try {
        const response = await fetch(`?handler=${handler}`, {
            method: "POST",
            headers: { "RequestVerificationToken": token }
        });

        const result = response.ok ? await response.json() : { success: false };

        if (!result.success) {
            showError(result.error || "Nie udało się wykonać akcji. Spróbuj ponownie.");
        }
    } catch {
        showError("Brak połączenia z aplikacją. Sprawdź, czy BingoOverlay działa.");
    }
}

function render(state) {
    view.render(state);

    const busy = !state.demo && state.phase !== "idle" && state.phase !== "finished";

    byId("startRace").disabled = busy;
    byId("demoRace").disabled = state.phase !== "idle" && state.phase !== "finished";
    byId("cancelRace").disabled = state.phase === "idle";
    byId("raceIdle").hidden = state.phase !== "idle";
}

byId("startRace").addEventListener("click", () => post("Start"));
byId("demoRace").addEventListener("click", () => post("Demo"));
byId("cancelRace").addEventListener("click", () => post("Cancel"));

connectRaceHub({
    RaceUpdated: render,
    RaceAppearanceUpdated: look => view.setAppearance(look)
}, async () => render(await (await fetch("?handler=State")).json()));

render(window.initialRaceState);
