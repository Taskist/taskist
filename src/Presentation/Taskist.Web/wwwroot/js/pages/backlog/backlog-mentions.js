var BacklogMentions = (function () {
    "use strict";

    var state = null;
    var timer = null;
    var requestNo = 0;

    function picked($root) {
        var list = $root.data("mentions");
        if (!list) {
            list = [];
            $root.data("mentions", list);
        }
        return list;
    }

    function encode($root, text) {
        var list = picked($root).slice().sort(function (a, b) { return b.name.length - a.name.length; });
        list.forEach(function (m) {
            text = text.split("@" + m.name).join(m.token);
        });
        return text;
    }

    function reset($root) {
        $root.data("mentions", []);
        close();
    }

    function queryAt(input) {
        var caret = input.selectionStart;
        if (caret !== input.selectionEnd) return null;
        var match = /(^|\s)@([^\s@]{0,30})$/.exec(input.value.slice(0, caret));
        if (!match) return null;
        return { start: caret - match[2].length - 1, term: match[2] };
    }

    function close() {
        if (state && state.$menu) state.$menu.remove();
        state = null;
        clearTimeout(timer);
    }

    function render() {
        if (!state) return;
        if (!state.$menu) {
            state.$menu = $('<ul class="mention-menu" role="listbox"></ul>');
            state.$input.closest(".comment-input-wrap").append(state.$menu);
        }

        state.$menu.empty();
        if (state.items.length === 0) {
            state.$menu.append($('<li class="mention-menu__empty"></li>').text(state.$root.data("mention-empty") || ""));
            return;
        }

        state.items.forEach(function (item, i) {
            var $btn = $('<button type="button" class="mention-menu__item" role="option"></button>')
                .toggleClass("is-active", i === state.index)
                .attr("aria-selected", i === state.index ? "true" : "false")
                .attr("data-index", i)
                .append($('<img alt="">').attr("src", item.photo))
                .append($("<span></span>").text(item.name));
            state.$menu.append($("<li></li>").append($btn));
        });
    }

    function search(term) {
        var url = state && state.$root.data("mention-url");
        if (!url) return;

        clearTimeout(timer);
        timer = setTimeout(function () {
            var current = ++requestNo;
            $.ajax({ url: url, data: { q: term }, dataType: "json" })
                .done(function (items) {
                    if (!state || current !== requestNo) return;
                    state.items = items || [];
                    state.index = 0;
                    render();
                })
                .fail(close);
        }, 150);
    }

    function choose(item) {
        if (!state || !item) return;

        var input = state.$input[0];
        var caret = input.selectionStart;
        var insert = "@" + item.name + " ";
        input.value = input.value.slice(0, state.start) + insert + input.value.slice(caret);
        var position = state.start + insert.length;
        input.setSelectionRange(position, position);

        var list = picked(state.$root);
        if (!list.some(function (m) { return m.token === item.token; }))
            list.push({ name: item.name, token: item.token });

        var $input = state.$input;
        close();
        $input.trigger("input").trigger("focus");
    }

    $(document).on("input click", ".comments-root .comment-input", function () {
        var $input = $(this);
        var query = queryAt(this);
        if (!query) {
            close();
            return;
        }

        if (!state || state.$input[0] !== this) {
            close();
            state = { $root: $input.closest(".comments-root"), $input: $input, $menu: null, items: [], index: 0 };
        }

        state.start = query.start;
        search(query.term);
    });

    $(document).on("mousedown", ".mention-menu__item", function (e) {
        e.preventDefault();
        if (state) choose(state.items[Number.parseInt($(this).attr("data-index"), 10)]);
    });

    $(document).on("blur", ".comments-root .comment-input", function () {
        setTimeout(function () {
            if (state && document.activeElement !== state.$input[0]) close();
        }, 150);
    });

    document.addEventListener("keydown", function (e) {
        if (!state || !state.$menu || e.target !== state.$input[0]) return;

        if (e.key === "Escape") {
            close();
        } else if (state.items.length === 0) {
            return;
        } else if (e.key === "ArrowDown") {
            state.index = (state.index + 1) % state.items.length;
            render();
        } else if (e.key === "ArrowUp") {
            state.index = (state.index - 1 + state.items.length) % state.items.length;
            render();
        } else if (e.key === "Enter" || e.key === "Tab") {
            choose(state.items[state.index]);
        } else {
            return;
        }

        e.preventDefault();
        e.stopPropagation();
    }, true);

    return { encode: encode, reset: reset };
})();
