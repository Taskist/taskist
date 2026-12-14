(function () {
    "use strict";

    var POLL_MS = 2000;

    function escapeHtml(text) {
        var div = document.createElement("div");
        div.textContent = text == null ? "" : String(text);
        return div.innerHTML;
    }

    function confirmThen(message, proceed) {
        if (window.JSManager && typeof window.JSManager.confirm === "function" && window.jQuery && window.jQuery.confirm) {
            window.JSManager.confirm(escapeHtml(message), proceed);
            return;
        }
        if (window.confirm(message)) proceed();
    }

    function initConfirmForms() {
        document.querySelectorAll("form[data-confirm]").forEach(function (form) {
            form.addEventListener("submit", function (event) {
                if (form.dataset.confirmed === "true") return;
                event.preventDefault();
                confirmThen(form.dataset.confirm, function () {
                    form.dataset.confirmed = "true";
                    form.submit();
                });
            });
        });
    }

    function initUpload() {
        var input = document.getElementById("importFile");
        if (!input) return;

        var drop = document.querySelector(".import-drop");
        var name = document.querySelector(".import-drop__name");
        var maxBytes = Number.parseInt(input.dataset.maxBytes, 10);

        function showFile() {
            var file = input.files && input.files[0];
            drop.classList.toggle("import-drop--error", false);
            if (!file) {
                name.textContent = name.dataset.empty;
                return;
            }
            if (!Number.isNaN(maxBytes) && file.size > maxBytes) {
                drop.classList.add("import-drop--error");
                name.textContent = input.dataset.tooLarge;
                input.value = "";
                return;
            }
            name.textContent = file.name + " · " + Math.max(1, Math.round(file.size / 1024)) + " KB";
        }

        input.addEventListener("change", showFile);
        ["dragenter", "dragover"].forEach(function (type) {
            drop.addEventListener(type, function (event) {
                event.preventDefault();
                drop.classList.add("import-drop--over");
            });
        });
        ["dragleave", "drop"].forEach(function (type) {
            drop.addEventListener(type, function () { drop.classList.remove("import-drop--over"); });
        });
        drop.addEventListener("drop", function (event) {
            event.preventDefault();
            if (event.dataTransfer && event.dataTransfer.files && event.dataTransfer.files.length) {
                input.files = event.dataTransfer.files;
                showFile();
            }
        });

        var form = input.closest("form");
        form.addEventListener("submit", function () {
            var button = form.querySelector("button[type=submit]");
            if (button && input.files && input.files.length) button.disabled = true;
        });
    }

    function initColumns() {
        var form = document.getElementById("importColumnsForm");
        if (!form) return;

        function refresh(row) {
            var target = row.querySelector(".js-import-target").value;
            row.classList.toggle("import-column--ignored", target === "");
            row.querySelectorAll(".js-import-option").forEach(function (option) {
                var fields = (option.dataset.for || "").split(" ");
                option.hidden = fields.indexOf(target) < 0;
            });
        }

        var rows = Array.prototype.slice.call(form.querySelectorAll(".import-column"));
        var noKey = document.querySelector(".js-import-nokey");
        function refreshKeyNotice() {
            if (!noKey) return;
            noKey.hidden = rows.some(function (row) { return row.querySelector(".js-import-target").value === "ExternalKey"; });
        }
        rows.forEach(function (row) {
            refresh(row);
            row.querySelector(".js-import-target").addEventListener("change", function () {
                refresh(row);
                refreshKeyNotice();
            });
        });
        refreshKeyNotice();

        form.addEventListener("submit", function () {
            var columns = rows.map(function (row) {
                var target = row.querySelector(".js-import-target").value;
                return {
                    Column: Number.parseInt(row.dataset.column, 10),
                    Target: target,
                    Format: row.querySelector(".js-import-format").value,
                    Separator: row.querySelector(".js-import-separator").value,
                    Pattern: row.querySelector(".js-import-pattern").value,
                    DateFormat: row.dataset.dateFormat || null
                };
            });
            document.getElementById("columnsJson").value = JSON.stringify(columns);
        });

        var sheet = document.getElementById("importSheet");
        if (sheet) {
            var previous = sheet.value;
            sheet.addEventListener("change", function () {
                var chosen = sheet.value;
                sheet.value = previous;
                confirmThen(sheet.dataset.confirm, function () {
                    sheet.value = chosen;
                    sheet.form.submit();
                });
            });
        }
    }

    function initValues() {
        var form = document.getElementById("importValuesForm");
        if (!form) return;

        var tagToggle = document.getElementById("tagImported");
        var tagName = document.getElementById("importTag");
        function refreshTag() { tagName.disabled = !tagToggle.checked; }
        if (tagToggle && tagName) {
            refreshTag();
            tagToggle.addEventListener("change", refreshTag);
        }

        form.addEventListener("submit", function () {
            if (tagName) tagName.disabled = false;
            var values = Array.prototype.map.call(form.querySelectorAll(".js-import-value"), function (select) {
                return { Field: select.dataset.field, Value: select.dataset.value, Target: select.value };
            });
            document.getElementById("valuesJson").value = JSON.stringify(values);
        });
    }

    function initDetail() {
        var detail = document.querySelector(".js-import-detail");
        if (!detail) return;

        var bar = detail.querySelector(".js-import-progress");
        var progress = detail.querySelector(".import-progress");
        function setPercent(value) {
            var percent = Math.max(0, Math.min(100, value));
            bar.style.width = percent + "%";
            progress.setAttribute("aria-valuenow", String(percent));
        }
        setPercent(Number.parseInt(bar.dataset.percent, 10) || 0);

        if (detail.dataset.active !== "true") return;

        function text(selector, value) {
            var element = detail.querySelector(selector);
            if (element) element.textContent = value;
        }

        function poll() {
            fetch(detail.dataset.statusUrl, { headers: { "X-Requested-With": "XMLHttpRequest" }, credentials: "same-origin" })
                .then(function (response) {
                    if (!response.ok) throw new Error(String(response.status));
                    return response.json();
                })
                .then(function (data) {
                    text(".js-import-processed", data.processed);
                    text(".js-import-created", data.created);
                    text(".js-import-skipped", data.skipped);
                    text(".js-import-errors", data.errors);
                    var status = document.querySelector(".js-import-status-text");
                    if (status) status.textContent = data.statusText;
                    setPercent(data.total > 0 ? Math.floor(data.processed * 100 / data.total) : 0);
                    if (data.active) window.setTimeout(poll, POLL_MS);
                    else window.location.reload();
                })
                .catch(function () {
                    window.setTimeout(poll, POLL_MS * 3);
                });
        }

        window.setTimeout(poll, POLL_MS);
    }

    function init() {
        initConfirmForms();
        initUpload();
        initColumns();
        initValues();
        initDetail();
    }

    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", init);
    else init();
})();
