(() => {
    const INK = "#2b2138";
    const COLORS = [
        "#ff5fa8", "#7dd8ff", "#7dffb2", "#ffd866", "#c99cff", "#ff8a5c",
        "#ff5d6c", "#5fe0d0", "#b6e85a", "#8f9bff", "#ffa9d8", "#ffb347"
    ];
    const MOTIONS = ["roll", "wobble", "hop", "hop", "hop", "roll"];

    const shine = '<ellipse cx="17" cy="15" rx="5" ry="3" fill="#fff" opacity=".75" transform="rotate(-35 17 15)"/>';

    const CANDIES = [
        `<circle cx="24" cy="24" r="19" fill="#fff"/>
         <path fill="var(--candy)" d="M24 24C22 14 27 8 33 7.500C38 11 41 14 42 19C36 17 29 18 24 24ZM24 24C34 22 40 27 40.500 33C37 38 34 41 29 42C31 36 30 29 24 24ZM24 24C26 34 21 40 15 40.500C10 37 7 34 6 29C12 31 19 30 24 24ZM24 24C14 26 8 21 7.500 15C11 10 14 7 19 6C17 12 18 19 24 24Z"/>
         <circle cx="24" cy="24" r="19" fill="none" stroke="${INK}" stroke-width="2.5"/>`,
        `<path d="M14 24L2 13Q6 24 2 35ZM34 24L46 13Q42 24 46 35Z" fill="var(--candy)" stroke="${INK}" stroke-width="2.5" stroke-linejoin="round"/>
         <ellipse cx="24" cy="24" rx="14" ry="12.500" fill="var(--candy)" stroke="${INK}" stroke-width="2.5"/>
         <path d="M21 12.500Q15 24 21 35.500M30 13Q24 24 30 35" fill="none" stroke="#fff" stroke-width="3" opacity=".8"/>`,
        `<rect x="22" y="30" width="4" height="17" rx="2" fill="#fff" stroke="${INK}" stroke-width="1.5"/>
         <circle cx="24" cy="19" r="17" fill="var(--candy)" stroke="${INK}" stroke-width="2.5"/>
         <path d="M24 19a3 3 0 0 1 6 0a7 7 0 0 1-13 1a10 10 0 0 1 19-3" fill="none" stroke="#fff" stroke-width="3.500" stroke-linecap="round"/>`,
        `<g fill="var(--candy)" stroke="${INK}" stroke-width="2.5">
            <circle cx="14" cy="10" r="5.500"/><circle cx="34" cy="10" r="5.500"/>
            <ellipse cx="11" cy="28" rx="6" ry="4.500" transform="rotate(30 11 28)"/><ellipse cx="37" cy="28" rx="6" ry="4.500" transform="rotate(-30 37 28)"/>
            <ellipse cx="16" cy="41" rx="6.500" ry="5"/><ellipse cx="32" cy="41" rx="6.500" ry="5"/>
            <ellipse cx="24" cy="32" rx="12" ry="11"/><circle cx="24" cy="17" r="11"/>
         </g>
         <g fill="${INK}"><circle cx="20" cy="16" r="1.800"/><circle cx="28" cy="16" r="1.800"/></g>
         <ellipse cx="24" cy="32" rx="6" ry="6" fill="#fff" opacity=".45"/>`,
        `<rect x="8" y="9" width="32" height="34" rx="11" fill="#fff" stroke="${INK}" stroke-width="2.5"/>
         <path d="M9 27h30v5q0 9-9 9H18q-9 0-9-9Z" fill="var(--candy)"/>
         <g fill="${INK}"><circle cx="18" cy="20" r="2.200"/><circle cx="30" cy="20" r="2.200"/></g>
         <path d="M20 24q4 4 8 0" fill="none" stroke="${INK}" stroke-width="2" stroke-linecap="round"/>`,
        `<circle cx="24" cy="24" r="18" fill="var(--candy)" stroke="${INK}" stroke-width="2.5"/>
         <g stroke="#fff" stroke-width="3.500" stroke-linecap="round"><path d="M14 27l5 2M28 12l2 5M31 30l4-3M21 35l5 1M13 18l3-3"/></g>
         ${shine}`
    ];

    const make = (tag, className, parent, text) => {
        const node = document.createElement(tag);
        node.className = className;
        if (text !== undefined) node.textContent = text;
        parent?.appendChild(node);
        return node;
    };

    function candy(racer, parent) {
        const node = make("span", `candy candy-${MOTIONS[racer.candy]}`, parent);
        node.style.setProperty("--candy", COLORS[racer.color]);
        node.innerHTML = `<svg viewBox="0 0 48 48" aria-hidden="true">${CANDIES[racer.candy]}</svg>`;
        return node;
    }

    function avatar(url, parent) {
        const image = make("img", "race-avatar", parent);
        image.alt = "";
        image.hidden = !url;
        if (url) image.src = url;
        return image;
    }

    window.createRaceView = function (root, appearance) {
        root.classList.add("race-view");
        root.replaceChildren();

        const sign = make("div", "race-sign", root);
        const title = make("h2", "race-title", sign);
        const status = make("p", "race-status", sign);
        status.setAttribute("aria-live", "polite");
        const body = make("div", "race-body", root);
        const count = make("div", "race-count", root);

        let key = "";
        let lanes = [];

        function setAppearance(look) {
            title.textContent = look.title || "Landrynkowy wyścig";
            root.style.setProperty("--race-track", look.trackColor);
            root.style.setProperty("--race-stripe", look.stripeColor);
            root.style.setProperty("--race-text", look.textColor);
            root.style.setProperty("--race-accent", look.accentColor);
            root.style.setProperty("--race-width", `${look.width}px`);
        }

        function statusText(state) {
            const seconds = Math.ceil(state.remainingMs / 1000);
            const demo = state.demo ? "Wyścig próbny. " : "";

            switch (state.phase) {
                case "joining":
                    return `Wpisz ${state.joinCommand}, żeby dołączyć. Zostało ${seconds} s`;
                case "countdown":
                    return `${demo}Cukierki na start!`;
                case "racing":
                    return demo + (state.boostEnabled ? `Dopinguj swojego: ${state.boostCommand}` : "Trwa bieg");
                default:
                    return `${demo}Meta!`;
            }
        }

        function buildJoining(state) {
            const list = make("ul", "race-joined", body);
            const total = make("p", "race-total", body);
            total.textContent = state.joinedCount === 0
                ? "Czekamy na pierwszego cukierka"
                : `Na liście: ${state.joinedCount}`;

            state.racers.forEach((racer, index) => {
                const item = make("li", "", list);
                candy({ candy: index % CANDIES.length, color: index % COLORS.length }, item);
                make("span", "", item, racer.name);
            });
        }

        function buildLanes(state) {
            lanes = state.racers.map(racer => {
                const lane = make("div", "race-lane", body);
                lane.style.setProperty("--candy", COLORS[racer.color]);
                const who = make("div", "race-who", lane);
                const image = avatar(racer.avatar, who);
                make("span", "race-name", who, racer.name);
                const track = make("div", "race-track", lane);
                const runner = make("div", "race-runner", track);
                make("span", "race-trail", runner);
                candy(racer, runner);
                return { image, runner };
            });
        }

        function updateLanes(state) {
            state.racers.forEach((racer, index) => {
                const lane = lanes[index];

                lane.runner.style.setProperty("--progress", racer.progress);
                lane.runner.style.setProperty("--turn", `${racer.progress * 1440}deg`);
                lane.runner.classList.toggle("is-moving", state.phase === "racing" && racer.place === 0);
                lane.runner.classList.toggle("is-boosted", racer.boosted);
                lane.runner.classList.toggle("is-caramel", racer.effect === "caramel");
                lane.runner.classList.toggle("is-fizz", racer.effect === "fizz");

                if (racer.avatar && lane.image.hidden) {
                    lane.image.src = racer.avatar;
                    lane.image.hidden = false;
                }
            });
        }

        function buildPodium(state) {
            const podium = make("ol", "race-podium", body);

            state.racers
                .filter(racer => racer.place >= 1 && racer.place <= 3)
                .sort((a, b) => a.place - b.place)
                .forEach(racer => {
                    const step = make("li", `podium-${racer.place}`, podium);
                    candy(racer, step);
                    avatar(racer.avatar, step);
                    make("span", "race-name", step, racer.name);
                    make("span", "podium-step", step, String(racer.place));
                });

            const sprinkles = make("div", "race-sprinkles", body);

            for (let i = 0; i < 40; i++) {
                const piece = make("i", "", sprinkles);
                piece.style.left = `${(i * 37) % 100}%`;
                piece.style.background = COLORS[i % COLORS.length];
                piece.style.animationDelay = `${(i % 10) * .18}s`;
            }
        }

        function render(state) {
            root.dataset.phase = state.phase;

            if (state.phase === "idle") {
                key = "";
                body.replaceChildren();
                count.textContent = "";
                return;
            }

            status.textContent = statusText(state);
            count.textContent = state.phase === "countdown" ? Math.max(1, Math.ceil(state.remainingMs / 1000)) : "";

            const view = state.phase === "countdown" || state.phase === "racing" ? "track" : state.phase;
            const next = `${view}|${state.joinedCount}|${state.racers.map(racer => racer.name).join(",")}`;

            if (next !== key) {
                key = next;
                body.replaceChildren();

                if (view === "joining") buildJoining(state);
                else if (view === "track") buildLanes(state);
                else buildPodium(state);
            }

            if (view === "track") updateLanes(state);
        }

        setAppearance(appearance);

        return { render, setAppearance };
    };

    window.connectRaceHub = function (handlers, onReconnect) {
        const connection = new signalR.HubConnectionBuilder()
            .withUrl("/bingoHub")
            .withAutomaticReconnect({
                nextRetryDelayInMilliseconds: ctx => Math.min(30000, 1000 * (ctx.previousRetryCount + 1))
            })
            .build();

        Object.entries(handlers).forEach(([name, handler]) => connection.on(name, handler));
        connection.onreconnected(onReconnect);

        const start = () => connection.start().catch(() => setTimeout(start, 5000));
        start();
    };
})();
