// Koło fortuny: rysowanie, zakręcenie i wynik. Wspólne dla nakładki i panelu.
(() => {
    const SVG = "http://www.w3.org/2000/svg";
    const CX = 200;
    const CY = 210;
    const RIM = 190;
    const FACE = 176;
    const PEG_RING = 183;
    const HUB = 30;
    const RESULT_VISIBLE_MS = 8000;

    function element(name, attributes, parent) {
        const node = document.createElementNS(SVG, name);
        Object.entries(attributes || {}).forEach(([key, value]) => node.setAttribute(key, value));
        parent?.appendChild(node);
        return node;
    }

    function point(angle, radius) {
        const rad = (angle - 90) * Math.PI / 180;
        return `${CX + radius * Math.cos(rad)} ${CY + radius * Math.sin(rad)}`;
    }

    window.createWheelView = function (root, appearance, options = {}) {
        root.classList.add("wheel-view");
        root.replaceChildren();

        const svg = element("svg", { viewBox: "0 0 400 410", role: "img", "aria-label": "Koło fortuny" });
        element("circle", { cx: CX, cy: CY, r: RIM, class: "wheel-rim" }, svg);
        const rotor = element("g", {}, svg);
        element("circle", { cx: CX, cy: CY, r: HUB, class: "wheel-hub" }, svg);
        element("circle", { cx: CX, cy: CY, r: 9, class: "wheel-axle" }, svg);
        const flapper = element("g", {}, svg);
        element("path", { d: `M ${CX - 15} 8 L ${CX + 15} 8 L ${CX} 52 Z`, class: "wheel-flapper" }, flapper);
        element("circle", { cx: CX, cy: 14, r: 5, class: "wheel-axle" }, flapper);
        root.appendChild(svg);

        const plate = document.createElement("div");
        plate.className = "wheel-plate";
        plate.setAttribute("aria-live", "polite");
        root.appendChild(plate);

        let look = appearance;
        let state = { items: [], visible: true, spin: null };
        let drawn = [];
        let segments = [];
        let rotation = 0;
        let phase = "idle";
        let winner = -1;
        let lastSpinId = null;
        let current = null;
        let frame = null;
        let timer = null;

        function colorFor(index, count) {
            const palette = [look.color1, look.color2, look.color3, look.color4];
            // Ostatni wycinek nie może mieć koloru pierwszego, bo się zleją.
            if (index === count - 1 && count > 1 && index % palette.length === 0) {
                return palette[1];
            }
            return palette[index % palette.length];
        }

        function draw(items) {
            drawn = items.slice();
            segments = [];
            rotor.replaceChildren();

            const count = items.length;

            if (count === 0) {
                element("circle", { cx: CX, cy: CY, r: FACE, fill: look.color1, opacity: .35 }, rotor);
                const hint = element("text", { x: CX, y: CY + 80, class: "wheel-empty" }, rotor);
                hint.textContent = "Dodaj pola w panelu";
                return;
            }

            const step = 360 / count;
            const arc = 2 * Math.PI * (FACE * .7) / count;
            const fontSize = Math.max(7, Math.min(20, arc * .7));
            const room = FACE - HUB - 22;

            // Przy bardzo wielu polach napisy i kołki zlewają się w plamę, więc je pomijamy.
            const labelled = arc >= 6;

            items.forEach((text, index) => {
                const group = element("g", { class: "wheel-segment" }, rotor);
                const from = index * step;
                const fill = colorFor(index, count);

                if (count === 1) {
                    element("circle", { cx: CX, cy: CY, r: FACE, fill }, group);
                } else {
                    element("path", {
                        d: `M ${CX} ${CY} L ${point(from, FACE)} A ${FACE} ${FACE} 0 ${step > 180 ? 1 : 0} 1 ${point(from + step, FACE)} Z`,
                        fill
                    }, group);
                }

                // Długi napis najpierw maleje, a dopiero potem jest ucinany.
                const size = Math.min(fontSize, Math.max(11, room / (text.length * .5)));
                const maxChars = Math.floor(room / (size * .5));

                const label = element("text", {
                    x: CX + FACE - 12,
                    y: CY,
                    class: "wheel-label",
                    "font-size": size,
                    transform: `rotate(${from + step / 2 - 90} ${CX} ${CY})`
                }, group);
                label.textContent = !labelled ? "" : text.length > maxChars ? `${text.slice(0, maxChars - 1)}…` : text;

                segments.push(group);
            });

            for (let index = 0; count <= 100 && index < count; index++) {
                const [x, y] = point(index * step, PEG_RING).split(" ");
                element("circle", { cx: x, cy: y, r: count > 40 ? 2 : 3.5, class: "wheel-peg" }, rotor);
            }
        }

        function rotate(value) {
            rotation = value;
            rotor.setAttribute("transform", `rotate(${value} ${CX} ${CY})`);
        }

        function flap(angle) {
            flapper.setAttribute("transform", `rotate(${angle} ${CX} 14)`);
        }

        function paint() {
            root.style.setProperty("--wheel-text", look.textColor);
            root.style.setProperty("--wheel-rim", look.rimColor);
            root.style.setProperty("--wheel-pointer", look.pointerColor);
            root.style.setProperty("--wheel-accent", look.color1);
            root.style.setProperty("--wheel-size", `${look.size}px`);
            draw(drawn);
            markWinner();
        }

        function markWinner() {
            segments.forEach((segment, index) =>
                segment.classList.toggle("is-dimmed", phase === "result" && index !== winner));
        }

        function setPhase(next) {
            phase = next;
            root.dataset.phase = next;
            root.classList.toggle("is-hidden", !state.visible && next === "idle" && options.hideable === true);
            options.onPhase?.(next, current);
        }

        function rest() {
            clearTimeout(timer);
            cancelAnimationFrame(frame);
            flap(0);
            winner = -1;
            draw(state.items.map(item => item.text));
            setPhase("idle");
        }

        function showResult(remaining) {
            setPhase("result");
            plate.textContent = drawn[winner];
            markWinner();
            timer = setTimeout(rest, remaining);
        }

        function start(spin) {
            clearTimeout(timer);
            cancelAnimationFrame(frame);

            current = spin;
            winner = spin.winnerIndex;
            draw(spin.items);

            const step = 360 / spin.items.length;
            const target = (spin.winnerIndex + .5 + spin.offset) * step;
            const turns = Math.max(4, Math.min(10, Math.round(spin.durationMs / 1000)));
            const from = rotation % 360;
            const distance = turns * 360 + (((-target - from) % 360) + 360) % 360;
            const startedAt = performance.now() - spin.elapsedMs;

            if (spin.elapsedMs >= spin.durationMs) {
                rotate(from + distance);
                showResult(Math.max(0, spin.durationMs + RESULT_VISIBLE_MS - spin.elapsedMs));
                return;
            }

            setPhase("spinning");

            let pegs = Math.floor(from / step);
            let bend = 0;
            let previous = performance.now();

            function tick(now) {
                const progress = Math.min(1, Math.max(0, (now - startedAt) / spin.durationMs));
                rotate(from + distance * (1 - Math.pow(1 - progress, 4)));

                const passed = Math.floor(rotation / step);
                bend = passed !== pegs ? -26 : bend * Math.exp(-(now - previous) / 70);
                pegs = passed;
                previous = now;
                flap(bend);

                if (progress < 1) {
                    frame = requestAnimationFrame(tick);
                } else {
                    flap(0);
                    showResult(RESULT_VISIBLE_MS);
                }
            }

            frame = requestAnimationFrame(tick);
        }

        const view = {
            applyState(next) {
                state = next;

                if (next.spin && next.spin.id !== lastSpinId) {
                    lastSpinId = next.spin.id;
                    start(next.spin);
                    return;
                }

                const texts = next.items.map(item => item.text);
                const changed = JSON.stringify(texts) !== JSON.stringify(drawn);

                // W trakcie kręcenia zmiany czekają; po wyniku od razu pokazujemy nowe pola.
                if (phase === "idle" || (phase === "result" && changed)) {
                    rest();
                }
            },
            setAppearance(next) {
                look = next;
                paint();
            }
        };

        paint();
        setPhase("idle");

        return view;
    };

    window.connectWheelHub = function (handlers, onReconnect) {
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
