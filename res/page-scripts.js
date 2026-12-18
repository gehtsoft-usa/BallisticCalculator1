// This file is inlined into every page, CHM pages included, so it must stay
// ES5 syntax: the CHM viewer (mk: protocol) uses the legacy IE engine.

var highlighterScripts = [
    'highlight.min.js',
    'highlight.cshtml.js',
    'highlight.luax.js',
    'highlight.ds.js'
];

function isChmPage() {
    return window.location.href.indexOf('mk:') === 0;
}

function isCodeCopyEnabled() {
    return typeof codeCopyEnabled === 'undefined' || codeCopyEnabled;
}

function loadStarted() {
    window.onload = loadCompleted;

    if (highlighterEnabled && !isChmPage()) {
        var head = document.getElementsByTagName('head')[0];
        for (var i = 0; i < highlighterScripts.length; i++) {
            var script = document.createElement('script');
            script.type = 'text/javascript';
            // dynamically inserted scripts are async by default; keep the order
            script.async = false;
            script.src = './highlighter/' + highlighterScripts[i];
            head.appendChild(script);
        }
    }
}

function loadCompleted() {
    if (isChmPage()) {
        return;
    }
    if (highlighterEnabled) {
        highlightCode();
    }
    if (isCodeCopyEnabled()) {
        addCopyButtons();
    }
}

function highlightCode() {
    if (typeof hljs === 'undefined') {
        return;
    }
    hljs.configure({ ignoreUnescapedHTML: true });
    if (window.hljsDefineCshtmlRazor) {
        hljs.registerLanguage('cshtml-razor', window.hljsDefineCshtmlRazor);
    }
    if (window.hljsDefineLuaX) {
        hljs.registerLanguage('luax', window.hljsDefineLuaX);
    }
    if (window.hljsDefineDocgen) {
        hljs.registerLanguage('ds', window.hljsDefineDocgen);
    }

    var blocks = document.querySelectorAll('pre code[class]');
    for (var i = 0; i < blocks.length; i++) {
        var block = blocks[i];
        var language = block.className.replace(/^\s+|\s+$/g, '').split(/\s+/)[0];
        // unknown language names are left as plain text instead of guessed
        if (!language || !hljs.getLanguage(language)) {
            continue;
        }
        try {
            hljs.highlightElement(block);
        }
        catch (e) {
            if (window.console) {
                console.warn('docgen: failed to highlight a ' + language + ' block', e);
            }
        }
    }
}

// ---- copy-to-clipboard button on code blocks ----

var lastCopyMessage = '';

function addCopyButtons() {
    // old engines (e.g. an embedded IE browser control) silently get no button
    if (!document.querySelectorAll || !document.addEventListener || !window.requestAnimationFrame) {
        return;
    }
    var blocks = document.querySelectorAll('pre > code');
    for (var i = 0; i < blocks.length; i++) {
        var code = blocks[i];
        var pre = code.parentNode;
        if (pre.getAttribute('data-copyable') !== null) {
            continue;
        }
        pre.setAttribute('data-copyable', '');

        var holder = document.createElement('span');
        holder.className = 'copy';

        var button = document.createElement('button');
        button.type = 'button';
        button.className = 'copy-button';
        button.setAttribute('aria-label', 'Copy code');
        var icon = document.createElement('span');
        icon.className = 'dripicons-copy';
        icon.setAttribute('aria-hidden', 'true');
        button.appendChild(icon);
        button.copyTarget = code;
        button.addEventListener('click', onCopyClick);

        // the bubble is the live region; it must stay outside the button
        var tip = document.createElement('span');
        tip.className = 'copy-tip';
        tip.setAttribute('role', 'status');

        holder.appendChild(button);
        holder.appendChild(tip);
        pre.insertBefore(holder, pre.firstChild);
    }
}

function getCodeText(code) {
    var text = code.innerText;
    if (typeof text !== 'string' || text.length === 0) {
        text = code.textContent || '';
    }
    // keep the indentation of the first line, drop surrounding blank lines
    return text.replace(/^(?:[ \t]*\r?\n)+/, '').replace(/\s+$/, '');
}

function onCopyClick(event) {
    var button = event.currentTarget;
    var text = getCodeText(button.copyTarget);
    if (!text) {
        return;
    }
    if (navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(text).then(
            function () { reportCopy(button, true); },
            function () { reportCopy(button, legacyCopy(text)); });
    }
    else {
        reportCopy(button, legacyCopy(text));
    }
}

// fallback for pages where the async clipboard API is missing or refused
function legacyCopy(text) {
    var previousFocus = document.activeElement;
    var field = document.createElement('textarea');
    field.value = text;
    field.setAttribute('readonly', '');
    field.style.cssText = 'position:fixed;top:0;opacity:0';
    document.body.appendChild(field);
    field.select();
    var ok = false;
    try {
        ok = document.execCommand('copy');
    }
    catch (e) {
        ok = false;
    }
    field.parentNode.removeChild(field);
    if (previousFocus && previousFocus.focus) {
        try {
            previousFocus.focus({ preventScroll: true });
        }
        catch (e) {
            previousFocus.focus();
        }
    }
    return ok;
}

function setCopyIcon(button, name) {
    button.firstChild.className = name;
}

function clearCopyState(button, tip) {
    button.removeAttribute('data-copied');
    button.removeAttribute('data-failed');
    setCopyIcon(button, 'dripicons-copy');
    tip.textContent = '';
}

function reportCopy(button, ok) {
    var tip = button.nextSibling;
    if (button.copyTimer) {
        clearTimeout(button.copyTimer);
    }
    clearCopyState(button, tip);

    var message = ok ? 'Copied' : 'Copy failed';
    // VoiceOver skips a message equal to the previous one; a no-break space makes it differ
    if (message === lastCopyMessage) {
        message = message + String.fromCharCode(160);
    }
    lastCopyMessage = message;

    button.setAttribute(ok ? 'data-copied' : 'data-failed', '');
    setCopyIcon(button, ok ? 'dripicons-checkmark' : 'dripicons-cross');
    window.requestAnimationFrame(function () {
        tip.textContent = message;
    });
    button.copyTimer = setTimeout(function () {
        clearCopyState(button, tip);
        button.copyTimer = null;
    }, 2000);
}


function hidediv(divname) {
    document.getElementById(divname).style.display = 'none';
}

function showdiv(divname) {
    document.getElementById(divname).style.display = 'inline';
}

function syncList() {
    if(window.parent.frames[0]) {
        window.parent.frames[0].selectItem(window.location.href, null, document.title);
    }
}

function syncList1(key) {
    if(window.parent.frames[0]) {
        window.parent.frames[0].selectItem(window.location.href, key + '.html', document.title);
    }
}