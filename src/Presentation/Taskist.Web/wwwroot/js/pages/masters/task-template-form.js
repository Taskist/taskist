(function () {
    "use strict";

    if (typeof tinymce !== "undefined" && document.getElementById("tplDescription")) {
        tinymce.remove("#tplDescription");
        tinymce.init({
            selector: "#tplDescription",
            menubar: false,
            height: 360,
            plugins: "link lists autolink table code",
            toolbar: "undo redo | blocks | bold italic underline | bullist numlist | table | link | removeformat | code",
            setup: function (editor) {
                editor.on("change keyup", function () { editor.save(); });
            }
        });
        $(document).off("submit.tplbody").on("submit.tplbody", "form", function () {
            if (tinymce.triggerSave) tinymce.triggerSave();
        });
    }

    function reloadModules() {
        var $project = $(".task-template-project");
        var $module = $(".task-template-module");
        if (!$project.length || !$module.length) return;

        var projectId = $project.val();
        var $empty = $module.find("option").first().clone().prop("selected", true);
        $module.empty().append($empty);

        if (!projectId) {
            $module.prop("disabled", true).trigger("change.select2");
            return;
        }

        $.getJSON($project.data("modules-url"), { project: projectId })
            .done(function (items) {
                (items || []).forEach(function (item) {
                    $module.append($("<option></option>").val(item.Value || item.value).text(item.Text || item.text));
                });
            })
            .always(function () {
                $module.prop("disabled", false).trigger("change.select2");
            });
    }

    $(function () {
        var $project = $(".task-template-project");
        if (!$project.length) return;

        $(".task-template-module").prop("disabled", !$project.val());
        $project.on("change", reloadModules);
    });
})();
