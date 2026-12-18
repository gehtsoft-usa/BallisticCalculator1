// Name search of the web content pane (web-hhc.html).
// The data comes from search-index.js written by write-search-index.xsl:
//   searchIndex   - entries [name, kind, owner, detail, brief, file]
//   searchStrings - localized messages
// ES5 syntax on purpose, like the rest of the template scripts.

(function () {
    var MAX_RESULTS = 100;
    var STATUS_DELAY = 400;

    var box = document.getElementById('search-box');
    var input = document.getElementById('search-input');
    var list = document.getElementById('search-results');
    var status = document.getElementById('search-status');

    if (!box || !input || !list || !status || typeof searchIndex === 'undefined' ||
        !document.querySelectorAll || !document.addEventListener) {
        return;
    }

    var strings = typeof searchStrings !== 'undefined' ? searchStrings : {};
    var entries = null;
    var statusTimer = null;

    box.removeAttribute('hidden');

    // ---- index preparation ----

    // lower-case suffixes of the name starting at each word:
    // "ContentFromPackage" gives contentfrompackage, frompackage, package
    function wordStarts(name) {
        var starts = [];
        for (var i = 0; i < name.length; i++) {
            var c = name.charAt(i);
            var prev = i > 0 ? name.charAt(i - 1) : '';
            var isWordChar = /[A-Za-z0-9]/.test(c);
            if (!isWordChar) {
                continue;
            }
            if (i === 0 || !/[A-Za-z0-9]/.test(prev) ||
                (/[A-Z]/.test(c) && /[a-z0-9]/.test(prev)) ||
                (/[0-9]/.test(c) && /[A-Za-z]/.test(prev))) {
                starts.push(name.substring(i).toLowerCase());
            }
        }
        return starts;
    }

    function prepare() {
        entries = [];
        for (var i = 0; i < searchIndex.length; i++) {
            var e = searchIndex[i];
            if (!e) {
                continue;
            }
            entries.push({
                data: e,
                name: e[0].toLowerCase(),
                full: (e[2] ? e[2] + '.' + e[0] : e[0]).toLowerCase(),
                brief: e[4].toLowerCase(),
                words: wordStarts(e[0])
            });
        }
    }

    // ---- matching ----

    function scoreToken(entry, token) {
        if (entry.name === token) {
            return 100;
        }
        if (entry.full === token) {
            return 90;
        }
        if (entry.name.indexOf(token) === 0) {
            return 80;
        }
        for (var i = 0; i < entry.words.length; i++) {
            if (entry.words[i].indexOf(token) === 0) {
                return 60;
            }
        }
        if (entry.name.indexOf(token) >= 0) {
            return 40;
        }
        if (entry.full.indexOf(token) >= 0) {
            return 30;
        }
        if (entry.brief.indexOf(token) >= 0) {
            return 5;
        }
        return -1;
    }

    function find(query) {
        var tokens = query.toLowerCase().split(/\s+/);
        var found = [];
        for (var i = 0; i < entries.length; i++) {
            var entry = entries[i];
            var total = 0;
            for (var t = 0; t < tokens.length; t++) {
                if (!tokens[t]) {
                    continue;
                }
                var score = scoreToken(entry, tokens[t]);
                if (score < 0) {
                    total = -1;
                    break;
                }
                total += score;
            }
            if (total > 0) {
                found.push({ entry: entry, score: total });
            }
        }
        found.sort(function (a, b) {
            if (a.score !== b.score) {
                return b.score - a.score;
            }
            if (a.entry.name.length !== b.entry.name.length) {
                return a.entry.name.length - b.entry.name.length;
            }
            return a.entry.full < b.entry.full ? -1 : (a.entry.full > b.entry.full ? 1 : 0);
        });
        return found;
    }

    // ---- rendering ----

    function span(className, text) {
        var s = document.createElement('span');
        s.className = className;
        s.appendChild(document.createTextNode(text));
        return s;
    }

    // the name with the first query word found in it marked
    function nameElement(name, query) {
        var s = document.createElement('span');
        s.className = 'search-name';
        var tokens = query.toLowerCase().split(/\s+/);
        var lower = name.toLowerCase();
        var token = '';
        var at = -1;
        for (var i = 0; i < tokens.length && at < 0; i++) {
            if (tokens[i]) {
                token = tokens[i];
                at = lower.indexOf(token);
            }
        }
        if (at < 0) {
            s.appendChild(document.createTextNode(name));
            return s;
        }
        var mark = document.createElement('mark');
        mark.appendChild(document.createTextNode(name.substr(at, token.length)));
        s.appendChild(document.createTextNode(name.substring(0, at)));
        s.appendChild(mark);
        s.appendChild(document.createTextNode(name.substring(at + token.length)));
        return s;
    }

    function resultItem(e, query) {
        var li = document.createElement('li');
        var a = document.createElement('a');
        a.href = e[5];
        a.target = 'docframe';

        var head = document.createElement('span');
        head.className = 'search-head';
        head.appendChild(nameElement(e[0], query));
        if (e[3]) {
            head.appendChild(span('search-detail', e[3]));
        }
        a.appendChild(head);
        a.appendChild(span('search-kind', e[1]));

        var info = e[2];
        if (e[4]) {
            info = info ? info + ' ' + String.fromCharCode(183) + ' ' + e[4] : e[4];
        }
        if (info) {
            a.appendChild(span('search-info', info));
        }
        a.title = (e[2] ? e[2] + '.' : '') + e[0] + (e[3] || '');
        li.appendChild(a);
        return li;
    }

    function setStatus(text) {
        if (statusTimer) {
            clearTimeout(statusTimer);
        }
        // debounced: the region would otherwise be announced on every key press
        statusTimer = setTimeout(function () {
            status.textContent = text;
        }, STATUS_DELAY);
    }

    function clearResults() {
        list.innerHTML = '';
        document.body.className = document.body.className.replace(/\s*\bsearching\b/g, '');
        setStatus('');
    }

    function update() {
        var query = input.value.replace(/^\s+|\s+$/g, '');
        if (!query) {
            clearResults();
            return;
        }
        if (!entries) {
            prepare();
        }
        var found = find(query);
        list.innerHTML = '';
        var count = Math.min(found.length, MAX_RESULTS);
        for (var i = 0; i < count; i++) {
            list.appendChild(resultItem(found[i].entry.data, query));
        }
        if (!/\bsearching\b/.test(document.body.className)) {
            document.body.className += ' searching';
        }
        if (found.length === 0) {
            setStatus(strings.none || 'No matches');
        }
        else if (found.length > count) {
            setStatus((strings.found || 'Found: ') + found.length + ', ' + (strings.shown || 'shown: ') + count);
        }
        else {
            setStatus((strings.found || 'Found: ') + found.length);
        }
    }

    // ---- keyboard ----

    function links() {
        return list.getElementsByTagName('a');
    }

    function focusLink(index) {
        var all = links();
        if (index < 0) {
            input.focus();
        }
        else if (index < all.length) {
            all[index].focus();
        }
    }

    input.addEventListener('input', update);

    input.addEventListener('keydown', function (event) {
        // do not act while an IME composition is in progress
        if (event.isComposing || event.keyCode === 229) {
            return;
        }
        if (event.key === 'ArrowDown' || event.key === 'Down') {
            event.preventDefault();
            focusLink(0);
        }
        else if (event.key === 'Enter') {
            var all = links();
            if (all.length > 0) {
                event.preventDefault();
                all[0].click();
            }
        }
        else if (event.key === 'Escape' || event.key === 'Esc') {
            if (input.value) {
                event.preventDefault();
                input.value = '';
                clearResults();
            }
        }
    });

    list.addEventListener('keydown', function (event) {
        var all = links();
        var current = -1;
        for (var i = 0; i < all.length; i++) {
            if (all[i] === document.activeElement) {
                current = i;
                break;
            }
        }
        if (current < 0) {
            return;
        }
        if (event.key === 'ArrowDown' || event.key === 'Down') {
            event.preventDefault();
            focusLink(Math.min(current + 1, all.length - 1));
        }
        else if (event.key === 'ArrowUp' || event.key === 'Up') {
            event.preventDefault();
            focusLink(current - 1);
        }
        else if (event.key === 'Escape' || event.key === 'Esc') {
            event.preventDefault();
            input.focus();
        }
    });
})();
