const wheelView = createWheelView(
    document.getElementById("wheelStage"),
    window.initialWheelAppearance,
    { hideable: true });

wheelView.applyState(window.initialWheelState);

connectWheelHub({
    WheelUpdated: state => wheelView.applyState(state),
    WheelAppearanceUpdated: appearance => wheelView.setAppearance(appearance)
}, () => location.reload());
