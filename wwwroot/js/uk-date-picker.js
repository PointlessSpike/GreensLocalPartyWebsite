(() => {
    const monthFormatter = new Intl.DateTimeFormat("en-GB", { month: "long", year: "numeric" });
    const weekdayNames = ["Mo", "Tu", "We", "Th", "Fr", "Sa", "Su"];

    function formatDate(date) {
        return `${String(date.getDate()).padStart(2, "0")}/${String(date.getMonth() + 1).padStart(2, "0")}/${date.getFullYear()}`;
    }

    function parseDate(value) {
        const match = value.trim().match(/^(\d{1,2})\/(\d{1,2})\/(\d{4})$/);
        if (!match) return null;

        const date = new Date(Number(match[3]), Number(match[2]) - 1, Number(match[1]));
        return date.getFullYear() === Number(match[3]) &&
            date.getMonth() === Number(match[2]) - 1 &&
            date.getDate() === Number(match[1])
            ? date
            : null;
    }

    function createPicker(input) {
        let selectedDate = parseDate(input.value) ?? new Date();
        let displayedMonth = new Date(selectedDate.getFullYear(), selectedDate.getMonth(), 1);
        const picker = document.createElement("div");
        picker.className = "uk-date-picker";
        picker.hidden = true;
        picker.setAttribute("role", "dialog");
        picker.setAttribute("aria-label", "Choose date");
        document.body.appendChild(picker);

        function closePicker() {
            picker.hidden = true;
        }

        function positionPicker() {
            const rect = input.getBoundingClientRect();
            picker.style.left = `${window.scrollX + rect.left}px`;
            picker.style.top = `${window.scrollY + rect.bottom + 4}px`;
        }

        function selectDate(date) {
            input.value = formatDate(date);
            input.setCustomValidity("");
            input.dispatchEvent(new Event("input", { bubbles: true }));
            input.dispatchEvent(new Event("change", { bubbles: true }));
            closePicker();
        }

        function renderPicker() {
            picker.replaceChildren();

            const header = document.createElement("div");
            header.className = "uk-date-picker-header";
            const previous = document.createElement("button");
            previous.type = "button";
            previous.textContent = "Previous";
            previous.addEventListener("click", event => {
                event.stopPropagation();
                displayedMonth = new Date(displayedMonth.getFullYear(), displayedMonth.getMonth() - 1, 1);
                renderPicker();
            });
            const title = document.createElement("strong");
            title.textContent = monthFormatter.format(displayedMonth);
            const next = document.createElement("button");
            next.type = "button";
            next.textContent = "Next";
            next.addEventListener("click", event => {
                event.stopPropagation();
                displayedMonth = new Date(displayedMonth.getFullYear(), displayedMonth.getMonth() + 1, 1);
                renderPicker();
            });
            header.append(previous, title, next);

            const grid = document.createElement("div");
            grid.className = "uk-date-picker-grid";
            weekdayNames.forEach(name => {
                const weekday = document.createElement("span");
                weekday.className = "uk-date-picker-weekday";
                weekday.textContent = name;
                grid.appendChild(weekday);
            });

            const firstDay = (displayedMonth.getDay() + 6) % 7;
            const daysInMonth = new Date(displayedMonth.getFullYear(), displayedMonth.getMonth() + 1, 0).getDate();
            for (let i = 0; i < firstDay; i++) grid.appendChild(document.createElement("span"));

            for (let day = 1; day <= daysInMonth; day++) {
                const date = new Date(displayedMonth.getFullYear(), displayedMonth.getMonth(), day);
                const dayButton = document.createElement("button");
                dayButton.type = "button";
                dayButton.textContent = String(day);
                dayButton.setAttribute("aria-label", formatDate(date));
                if (date.toDateString() === selectedDate.toDateString()) dayButton.className = "active";
                dayButton.addEventListener("click", () => selectDate(date));
                grid.appendChild(dayButton);
            }

            picker.append(header, grid);
            positionPicker();
        }

        function openPicker() {
            const enteredDate = parseDate(input.value);
            if (enteredDate) {
                selectedDate = enteredDate;
                displayedMonth = new Date(enteredDate.getFullYear(), enteredDate.getMonth(), 1);
            }
            renderPicker();
            picker.hidden = false;
        }

        input.addEventListener("change", () => {
            if (!input.value) {
                input.setCustomValidity("");
                return;
            }

            const date = parseDate(input.value);
            if (!date) {
                input.setCustomValidity("Enter a date as day/month/year.");
                return;
            }

            input.value = formatDate(date);
            input.setCustomValidity("");
        });
        input.addEventListener("input", () => input.setCustomValidity(""));
        input.addEventListener("focus", openPicker);
        document.addEventListener("click", event => {
            if (!picker.hidden && !picker.contains(event.target) && event.target !== input) {
                closePicker();
            }
        });
        document.addEventListener("keydown", event => {
            if (event.key === "Escape") closePicker();
        });
    }

    document.addEventListener("DOMContentLoaded", () => {
        document.querySelectorAll("[data-uk-date-picker]").forEach(createPicker);
    });
})();
