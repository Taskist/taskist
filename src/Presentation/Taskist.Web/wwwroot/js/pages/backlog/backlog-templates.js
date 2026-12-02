(function () {
    "use strict";

    var $root = $("#taskTemplatePicker");
    if (!$root.length) return;

    var $picker = $("#TaskTemplatePicker");
    var templates = [];
    var lastApplied = null;
    var lastTypeId = null;
    var touched = { severity: false, module: false, tags: false };

    function editor() {
        return window.tinymce ? tinymce.get("Description") : null;
    }

    function whenEditorReady(callback, attempts) {
        var ed = editor();
        if (ed && ed.initialized) { callback(ed); return; }
        if ((attempts || 0) > 100) { callback(null); return; }
        setTimeout(function () { whenEditorReady(callback, (attempts || 0) + 1); }, 100);
    }

    function currentHtml() {
        var ed = editor();
        return ed ? ed.getContent() : ($("#Description").val() || "");
    }

    function isBlank(html) {
        return $("<div>").html(html || "").text().replace(/ /g, " ").trim().length === 0
            && !/<(img|table|video)\b/i.test(html || "");
    }

    function normalize(html) {
        return $("<div>").html(html || "").html().replace(/\s+/g, " ").trim();
    }

    function untouched() {
        var html = currentHtml();
        return isBlank(html) || (lastApplied !== null && normalize(html) === lastApplied);
    }

    function find(id) {
        id = Number.parseInt(id, 10);
        return templates.find(function (t) { return t.id === id; }) || null;
    }

    function defaultFor(typeId) {
        typeId = Number.parseInt(typeId, 10);
        return templates.find(function (t) { return t.taskTypeId === typeId; }) || null;
    }

    function setSelect($select, value) {
        if (!$select.length || value == null) return;
        if ($select.find('option[value="' + value + '"]').length === 0) return;
        $select.val(String(value)).trigger("change");
    }

    function apply(template) {
        var html = template ? template.description : "";
        var ed = editor();
        if (ed) {
            ed.setContent(html);
            ed.save();
        } else {
            $("#Description").val(html);
        }
        lastApplied = template ? normalize(html) : null;
        $picker.val(template ? String(template.id) : "");

        if (!template) return;

        if (!touched.severity) setSelect($("#SeverityId"), template.severityId);
        if (!touched.module) setSelect($("#ModuleId"), template.moduleId);

        var $tags = $(".backlog-tags");
        if (!touched.tags && $tags.length && template.tagIds && template.tagIds.length) {
            var known = template.tagIds.map(String).filter(function (v) {
                return $tags.find('option[value="' + v + '"]').length > 0;
            });
            if (known.length) $tags.val(known).trigger("change");
        }
    }

    function offer(template, onKeep) {
        if (untouched()) {
            apply(template);
            return;
        }

        var text = String($root.data("label-replace-text")).replace("{0}", template ? template.name : $root.data("label-none"));
        $.confirm({
            title: $root.data("label-replace-title"),
            icon: "fas fa-file-lines",
            type: "orange",
            columnClass: "medium",
            content: $("<p></p>").text(text).prop("outerHTML"),
            buttons: {
                replace: { text: $root.data("label-replace"), btnClass: "btn-warning", action: function () { apply(template); } },
                keep: { text: $root.data("label-keep"), action: function () { if (onKeep) onKeep(); } }
            }
        });
    }

    function render() {
        $picker.empty().append($("<option></option>").val("").text($root.data("label-none")));
        templates.forEach(function (t) {
            $picker.append($("<option></option>").val(String(t.id)).text(t.name));
        });
        $root.toggleClass("d-none", templates.length === 0);
    }

    function start() {
        lastTypeId = $("#TaskTypeId").val();

        $.getJSON($root.data("url"), { project: $root.data("project") })
            .done(function (items) {
                templates = items || [];
                render();
                if (templates.length === 0) return;

                whenEditorReady(function () {
                    var initial = defaultFor($("#TaskTypeId").val());
                    if (initial && isBlank(currentHtml())) apply(initial);
                });
            });

        $("#TaskTypeId").on("change", function () {
            var typeId = $(this).val();
            if (typeId === lastTypeId || templates.length === 0) return;
            lastTypeId = typeId;

            var next = defaultFor(typeId);
            var selected = find($picker.val());
            if ((next && selected && next.id === selected.id) || (!next && !selected)) return;
            if (!next && isBlank(currentHtml())) { $picker.val(""); return; }

            offer(next, null);
        });

        var previous = "";
        $picker.on("focus", function () { previous = $picker.val(); })
            .on("change", function () {
                var chosen = find($picker.val());
                var keep = previous;
                offer(chosen, function () { $picker.val(keep); });
                previous = $picker.val();
            });

        $("#SeverityId").on("select2:select select2:unselect", function () { touched.severity = true; });
        $("#ModuleId").on("select2:select select2:unselect", function () { touched.module = true; });
        $(".backlog-tags").on("select2:select select2:unselect", function () { touched.tags = true; });
    }

    $(start);
})();
