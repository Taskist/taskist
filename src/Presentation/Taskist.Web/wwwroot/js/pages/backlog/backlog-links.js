(function () {
    "use strict";

    function card() { return $("#taskLinksCard"); }

    function escapeHtml(value) {
        return $("<div>").text(value == null ? "" : String(value)).html();
    }

    function initPicker($card) {
        var $target = $card.find(".task-link-target");
        if (!$target.length || !$.fn.select2) return;

        $target.select2({
            width: "100%",
            placeholder: $card.data("label-search"),
            allowClear: true,
            minimumInputLength: 1,
            dropdownParent: $card,
            ajax: {
                url: $card.data("candidates-url"),
                dataType: "json",
                delay: 250,
                data: function (params) { return { q: params.term }; },
                processResults: function (data) { return { results: data || [] }; }
            }
        }).on("change", function () {
            $card.find(".task-link-add").prop("disabled", !$(this).val());
        });
    }

    function load() {
        var $card = card();
        if (!$card.length) return;

        $.get($card.data("url"))
            .done(function (html) {
                $card.find(".task-links-body").html(html);
                initPicker($card);
            })
            .fail(function () {
                $card.find(".task-links-body").empty();
            });
    }

    function post(url, data, onDone) {
        $.ajax({
            type: "POST",
            url: url,
            data: JSManager.addAntiForgeryToken(data),
            dataType: "json"
        }).done(function (r) {
            if (r && r.status === 2000) {
                JSManager.showSuccess(r.message);
                load();
                $(document).trigger("backlog:saved");
                if (onDone) onDone();
            } else {
                JSManager.showError(r ? r.message : "Failed");
            }
        }).fail(function () {
            JSManager.showError("Failed");
        });
    }

    $(document)
        .on("click", "#taskLinksCard .task-link-add", function () {
            var $card = card();
            var otherId = $card.find(".task-link-target").val();
            if (!otherId) return;

            var $btn = $(this).prop("disabled", true);
            post($card.data("add-url"), {
                id: $card.data("task-id"),
                otherId: otherId,
                relation: $card.find(".task-link-relation").val()
            }, null);
            setTimeout(function () { $btn.prop("disabled", false); }, 600);
        })
        .on("click", "#taskLinksCard .task-link-remove", function () {
            var $card = card();
            var linkId = $(this).data("link-id");
            var label = $(this).closest(".task-link").find(".task-link__task").text();
            JSManager.confirm(escapeHtml(String($card.data("label-remove-confirm")).replace("{0}", label)), function () {
                post($card.data("remove-url"), { id: $card.data("task-id"), linkId: linkId }, null);
            });
        });

    $(function () { load(); });
})();
