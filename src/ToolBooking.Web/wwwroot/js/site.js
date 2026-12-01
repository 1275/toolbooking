// Remember the user's name so they do not type it every time.
(function () {
    const KEY = "toolbooking.name";
    const input = document.querySelector("[data-remember-name]");
    if (!input) return;
    try {
        if (!input.value) input.value = localStorage.getItem(KEY) || "";
        input.form?.addEventListener("submit", () => localStorage.setItem(KEY, input.value.trim()));
    } catch { /* storage blocked: ignore */ }
})();

// Live "ends at" preview on the booking form.
(function () {
    const form = document.querySelector("[data-booking-form]");
    if (!form) return;
    const start = form.querySelector("[name='Input.Start']");
    const amount = form.querySelector("[name='Input.Amount']");
    const unitInputs = form.querySelectorAll("[name='Input.Unit']");
    const out = document.getElementById("endPreview");

    function unit() {
        const checked = [...unitInputs].find(u => u.checked || u.tagName === "SELECT");
        return checked ? checked.value : "Hours";
    }

    function update() {
        const s = new Date(start.value);
        const n = parseInt(amount.value, 10);
        if (isNaN(s.getTime()) || !(n > 0)) { out.textContent = ""; return; }
        const e = new Date(s);
        if (unit() === "Hours") e.setHours(e.getHours() + n);
        else if (unit() === "Days") e.setDate(e.getDate() + n);
        else e.setDate(e.getDate() + 7 * n);
        out.textContent = "Ends " + e.toLocaleString(undefined, { weekday: "short", day: "numeric", month: "short", hour: "2-digit", minute: "2-digit" });
    }

    [start, amount, ...unitInputs].forEach(el => { el.addEventListener("input", update); el.addEventListener("change", update); });
    update();
})();
