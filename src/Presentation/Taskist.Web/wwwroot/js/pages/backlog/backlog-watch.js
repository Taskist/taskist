(function () {
    "use strict";

    var $cfg = $("#backlog-watch-config");
    if (!$cfg.length) return;

    var cfg = {
        id: Number.parseInt($cfg.data("id"), 10),
        stateUrl: $cfg.data("state-url"),
        toggleUrl: $cfg.data("toggle-url"),
        watch: $cfg.data("label-watch"),
        watching: $cfg.data("label-watching"),
        hint: $cfg.data("label-hint"),
        unwatchHint: $cfg.data("label-unwatch-hint"),
        list: $cfg.data("label-list"),
        none: $cfg.data("label-none"),
        error: $cfg.data("label-error")
    };

    var $root = null;
    var current = null;

    function build() {
        $root = $('<span class="btn-group me-2 task-watch" role="group"></span>');
        $root.append(
            $('<button type="button" class="btn btn-sm task-watch__toggle"></button>')
                .append('<i class="task-watch__icon me-1"></i>')
                .append('<span class="task-watch__label"></span>')
        );
        $root.append(
            $('<button type="button" class="btn btn-sm dropdown-toggle task-watch__count" data-coreui-toggle="dropdown" aria-expanded="false"></button>')
                .attr("title", cfg.list)
                .attr("aria-label", cfg.list)
        );
        $root.append('<ul class="dropdown-menu dropdown-menu-end task-watch__list"></ul>');
        $("#pageButtons").prepend($root);
    }

    function render(state) {
        if (!state || !state.enabled) {
            if ($root) $root.remove();
            $root = null;
            return;
        }

        current = state;
        if (!$root) build();

        var watching = state.watching === true;
        var tone = watching ? "btn-primary" : "btn-outline-primary";

        $root.find(".task-watch__toggle")
            .removeClass("btn-primary btn-outline-primary").addClass(tone)
            .attr("aria-pressed", watching ? "true" : "false")
            .attr("title", watching ? cfg.unwatchHint : cfg.hint);
        $root.find(".task-watch__icon").attr("class", (watching ? "fas fa-eye" : "far fa-eye") + " task-watch__icon me-1");
        $root.find(".task-watch__label").text(watching ? cfg.watching : cfg.watch);
        $root.find(".task-watch__count")
            .removeClass("btn-primary btn-outline-primary").addClass(tone)
            .text(state.count || 0);

        var $list = $root.find(".task-watch__list").empty();
        $list.append($('<li></li>').append($('<h6 class="dropdown-header"></h6>').text(cfg.list)));
        if (!state.watchers || state.watchers.length === 0) {
            $list.append($('<li></li>').append($('<span class="dropdown-item-text text-muted small"></span>').text(cfg.none)));
            return;
        }

        state.watchers.forEach(function (name) {
            $list.append($('<li></li>').append(
                $('<span class="dropdown-item-text"></span>')
                    .append('<i class="far fa-user me-2 text-muted"></i>')
                    .append(document.createTextNode(name))
            ));
        });
    }

    function load() {
        JSManager.ajaxGet(cfg.stateUrl, {}, undefined, render);
    }

    $(document).on("click", ".task-watch__toggle", function () {
        var $btn = $(this).prop("disabled", true);
        var next = !(current && current.watching === true);
        $.ajax({
            type: "POST",
            url: cfg.toggleUrl,
            data: JSManager.addAntiForgeryToken({ id: cfg.id, watching: next }),
            dataType: "json",
            success: render,
            error: function () {
                if (JSManager.showError) JSManager.showError(cfg.error);
            },
            complete: function () {
                $btn.prop("disabled", false);
            }
        });
    });

    $(document).on("backlog:saved comments:added", function () {
        if ($root) load();
    });

    $(function () {
        load();
    });
})();
