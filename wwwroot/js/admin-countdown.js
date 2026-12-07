const token = document.querySelector('input[name="__RequestVerificationToken"]').value;

document.getElementById("setCountdownDuration")
    ?.addEventListener("click", async () => {

        const input =
            document.getElementById("countdownMinutes");

        const minutes = Number(input.value);

        if (!Number.isInteger(minutes) || minutes < 1 || minutes > 1440) {
            alert("Wpisz liczbę minut od 1 do 1440.");
            return;
        }

        const response = await fetch("?handler=SetCountdownDuration", {
            method: "POST",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded",
                "RequestVerificationToken": token
            },
            body: `minutes=${encodeURIComponent(minutes)}`
        });

        if (!response.ok) {
            console.error(
                "SetCountdownDuration error",
                response.status
            );
        }
    });


document.getElementById("startCountdown")
    ?.addEventListener("click", async () => {

        const response = await fetch("?handler=StartCountdown", {
            method: "POST",
            headers: {
                "RequestVerificationToken": token
            }
        });

        if (!response.ok) {
            console.error(
                "StartCountdown error",
                response.status
            );
        }
    });


document.getElementById("pauseCountdown")
    ?.addEventListener("click", async () => {

        const response = await fetch("?handler=PauseCountdown", {
            method: "POST",
            headers: {
                "RequestVerificationToken": token
            }
        });

        if (!response.ok) {
            console.error(
                "PauseCountdown error",
                response.status
            );
        }
    });


document.getElementById("resetCountdown")
    ?.addEventListener("click", async () => {

        const response = await fetch("?handler=ResetCountdown", {
            method: "POST",
            headers: {
                "RequestVerificationToken": token
            }
        });

        if (!response.ok) {
            console.error(
                "ResetCountdown error",
                response.status
            );
        }
    });


document.getElementById("saveCountdownAppearance")
    ?.addEventListener("click", async () => {

        const digitColor =
            document.getElementById("countdownDigitColor").value;

        const backgroundColor =
            document.getElementById("countdownBackgroundColor").value;

        const transparentBackground =
            document.getElementById("countdownTransparentBackground").checked;

        const body = new URLSearchParams({
            digitColor,
            backgroundColor,
            transparentBackground
        });

        const response = await fetch("?handler=SaveCountdownAppearance", {
            method: "POST",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded",
                "RequestVerificationToken": token
            },
            body
        });

        if (!response.ok) {
            console.error(
                "SaveCountdownAppearance error",
                response.status
            );
        }
    });