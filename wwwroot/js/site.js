(() => {
    "use strict";
    const menuButton = document.querySelector("#menu-toggle");
    function toggleMenu(open) {
        document.body.classList.toggle("show-menu", open);
        menuButton?.setAttribute("aria-expanded", String(open));
        if (open) document.querySelector(".sidebar .brand")?.focus();
        else menuButton?.focus();
    }
    menuButton?.addEventListener("click", () => toggleMenu(true));
    document.querySelector(".scrim")?.addEventListener("click", () => toggleMenu(false));
    document.addEventListener("keydown", e => {
        if (e.key === "Escape" && document.body.classList.contains("show-menu")) toggleMenu(false);
    });

    document.querySelector(".print")?.addEventListener("click", () => window.print());
    document.querySelectorAll("[data-confirm]").forEach(form => {
        form.addEventListener("submit", e => {
            if (!window.confirm(form.dataset.confirm)) e.preventDefault();
        });
    });
    const filters = document.querySelector("#filters");
    document.querySelector('[name="pageSize"]')?.addEventListener("change", () => filters.requestSubmit());

    const search = document.querySelector("#student-search");
    const students = document.querySelector("#StudentId");
    search?.addEventListener("input", () => {
        const key = search.value.trim().normalize("NFD").replace(/[\u0300-\u036f]/g, "")
            .toLowerCase().replace(/đ/g, "d").replace(/\s+/g, " ");
        const matches = [];
        for (const opt of students.options) {
            if (!opt.value) continue;
            opt.hidden = !opt.dataset.key.includes(key);
            if (!opt.hidden) matches.push(opt);
        }
        students.value = matches.length === 1 ? matches[0].value : "";
        document.querySelector("#student-count").textContent = key ? matches.length + " sinh viên phù hợp" : "";
    });

    const form = document.querySelector("#grade-form");
    if (!form) return;
    const exam = form.querySelector("select#ExamId");
    const inputs = [...form.querySelectorAll(".skills input[type=number]")];
    const sources = [...form.querySelectorAll(".skills select")];
    function calculate() {
        const config = exam.selectedOptions[0]?.dataset;
        const line = document.querySelector("#threshold");
        const mean = document.querySelector("#mean");
        const verdict = document.querySelector("#verdict");
        line.textContent = config?.mark
            ? "Điểm đạt phần 1 từ " + config.mark + ", phần 2 từ " + config.min + "."
            : "Chọn đợt thi để xem ngưỡng đạt.";
        sources.forEach((box, i) => {
            const el = inputs[i];
            for (const opt of box.options) {
                if (!opt.value) continue;
                const src = opt.dataset;
                opt.hidden = opt.disabled = !(src.student === students.value && src.lang === config?.lang &&
                    src.level === config.level && config.date > src.date && config.date <= src.end);
                if (opt.disabled && opt.selected) box.value = "";
            }
            if (box.value) el.value = box.selectedOptions[0].dataset.score;
            else if (el.readOnly) el.value = "";
            el.readOnly = !!box.value;
            el.required = !box.value;
        });
        mean.textContent = "—";
        verdict.className = "";
        verdict.textContent = "Chưa đủ thông tin";
        if (!config?.mark || inputs.some(el => !el.value || !el.validity.valid)) return;
        const count = inputs.filter((el,i) => sources[i].value || el.valueAsNumber >= Number(i ? config.min : config.mark)).length;
        mean.textContent = count + " / 2";
        verdict.className = "outcome " + (count === 2 ? "pass" : "fail");
        verdict.textContent = count === 2 ? "Đạt" : "Chưa đạt";
    }
    form.addEventListener("input", calculate);
    form.addEventListener("change", calculate);
    calculate();
})();
