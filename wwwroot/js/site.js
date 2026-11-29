// ===== MÓDULO CENTRALIZADO DE ACCESIBILIDAD (WCAG 2.2) =====
(function () {
    "use strict";

    if (window.__mkgAccessibilityInitialized) return;
    window.__mkgAccessibilityInitialized = true;

    const ACCESSIBILITY_STORAGE_KEY = "grupo-mkg-accessibility-state";
    const VALID_TEXT_SIZES = ["small", "normal", "large"];
    const VALID_LINE_SPACINGS = ["compact", "normal", "wide"];
    const READER_SELECTOR = "h1, h2, h3, h4, p, label, button, a, td, th, .metric-card, .inv-card, .feature-item, .alert, .subtitle";

    const DEFAULT_STATE = {
        textSize: "normal",
        lineSpacing: "normal",
        highContrast: false,
        daltonism: false,
        dyslexicFont: false,
        underlineLinks: false,
        textReader: false
    };

    let accState = { ...DEFAULT_STATE };
    let hoverTimeout = null;
    let activeReaderEl = null;

    function sanitizeState(raw) {
        if (!raw || typeof raw !== "object") return { ...DEFAULT_STATE };
        return {
            textSize: VALID_TEXT_SIZES.includes(raw.textSize) ? raw.textSize : "normal",
            lineSpacing: VALID_LINE_SPACINGS.includes(raw.lineSpacing) ? raw.lineSpacing : "normal",
            highContrast: Boolean(raw.highContrast),
            daltonism: Boolean(raw.daltonism),
            dyslexicFont: Boolean(raw.dyslexicFont),
            underlineLinks: Boolean(raw.underlineLinks),
            textReader: Boolean(raw.textReader)
        };
    }

    function loadAccessibilityState() {
        try {
            const saved = localStorage.getItem(ACCESSIBILITY_STORAGE_KEY);
            if (saved) {
                accState = sanitizeState(JSON.parse(saved));
            }
        } catch (e) {
            accState = { ...DEFAULT_STATE };
        }
    }

    function saveAccessibilityState() {
        try {
            localStorage.setItem(ACCESSIBILITY_STORAGE_KEY, JSON.stringify(accState));
        } catch (e) { }
    }

    function announceStatus(message) {
        const statusEl = document.getElementById("accessibilityStatus");
        if (!statusEl) return;
        statusEl.textContent = "";
        setTimeout(() => {
            statusEl.textContent = message;
        }, 30);
    }

    function clearReaderHighlight() {
        if (activeReaderEl) {
            activeReaderEl.classList.remove("text-reader-active");
            activeReaderEl = null;
        }
    }

    function speakText(text) {
        if (!window.speechSynthesis || !text) return;
        try {
            window.speechSynthesis.cancel();
            const utterance = new SpeechSynthesisUtterance(text);
            utterance.lang = "es-ES";
            utterance.rate = 0.95;
            window.speechSynthesis.speak(utterance);
        } catch (e) { }
    }

    function handleTextReaderEvent(e) {
        if (!accState.textReader || !e.target || typeof e.target.closest !== "function") return;
        const textEl = e.target.closest(READER_SELECTOR);
        if (!textEl || textEl === activeReaderEl) return;

        const text = (textEl.innerText || textEl.textContent || "").replace(/\s+/g, " ").trim();
        if (!text) return;

        clearReaderHighlight();
        activeReaderEl = textEl;
        activeReaderEl.classList.add("text-reader-active");

        if (hoverTimeout) clearTimeout(hoverTimeout);
        hoverTimeout = setTimeout(() => speakText(text), 250);
    }

    function initAccessibility() {
        const toggleBtn = document.getElementById("accessibilityToggle");
        const panel = document.getElementById("accessibilityPanel");
        const closeBtn = document.getElementById("closePanel");
        const counter = document.getElementById("accessibilityCounter");
        const resetBtn = document.getElementById("resetAccessibility");

        function openPanel() {
            if (!panel || !toggleBtn) return;
            panel.classList.add("active");
            toggleBtn.classList.add("active");
            panel.setAttribute("aria-hidden", "false");
            toggleBtn.setAttribute("aria-expanded", "true");
            toggleBtn.setAttribute("aria-label", "Cerrar panel de accesibilidad");
            if (closeBtn) {
                setTimeout(() => closeBtn.focus(), 50);
            }
        }

        function closePanel(restoreFocus) {
            if (!panel || !toggleBtn) return;
            const wasOpen = panel.classList.contains("active");
            panel.classList.remove("active");
            toggleBtn.classList.remove("active");
            panel.setAttribute("aria-hidden", "true");
            toggleBtn.setAttribute("aria-expanded", "false");
            toggleBtn.setAttribute("aria-label", "Abrir panel de accesibilidad");
            if (restoreFocus && wasOpen) {
                toggleBtn.focus();
            }
        }

        function updateCounter() {
            if (!counter) return;
            let count = 0;
            if (accState.textSize !== "normal") count++;
            if (accState.lineSpacing !== "normal") count++;
            if (accState.highContrast) count++;
            if (accState.daltonism) count++;
            if (accState.dyslexicFont) count++;
            if (accState.underlineLinks) count++;
            if (accState.textReader) count++;
            counter.textContent = String(count);
            counter.style.display = count > 0 ? "inline-block" : "none";
        }

        function syncControls() {
            const hc = document.getElementById("highContrast");
            const dl = document.getElementById("daltonism");
            const df = document.getElementById("dyslexicFont");
            const ul = document.getElementById("underlineLinks");
            const tr = document.getElementById("textReader");

            if (hc) hc.checked = accState.highContrast;
            if (dl) dl.checked = accState.daltonism;
            if (df) df.checked = accState.dyslexicFont;
            if (ul) ul.checked = accState.underlineLinks;
            if (tr) tr.checked = accState.textReader;

            document.querySelectorAll("[data-size]").forEach(btn => {
                const isActive = btn.dataset.size === accState.textSize;
                btn.classList.toggle("active", isActive);
                btn.setAttribute("aria-pressed", isActive ? "true" : "false");
            });

            document.querySelectorAll("[data-line]").forEach(btn => {
                const isActive = btn.dataset.line === accState.lineSpacing;
                btn.classList.toggle("active", isActive);
                btn.setAttribute("aria-pressed", isActive ? "true" : "false");
            });
        }

        function applyAccessibility(shouldSave) {
            const body = document.body;
            const html = document.documentElement;
            if (!body) return;

            body.classList.remove("text-small", "text-normal", "text-large");
            if (accState.textSize !== "normal") {
                body.classList.add("text-" + accState.textSize);
            }

            body.classList.remove("line-spacing-compact", "line-spacing-normal", "line-spacing-wide");
            if (accState.lineSpacing !== "normal") {
                body.classList.add("line-spacing-" + accState.lineSpacing);
            }

            body.classList.toggle("high-contrast", accState.highContrast);
            body.classList.toggle("daltonism", accState.daltonism);
            body.classList.toggle("font-dyslexic", accState.dyslexicFont);
            html.classList.toggle("font-dyslexic", accState.dyslexicFont);
            body.classList.toggle("underline-links", accState.underlineLinks);

            if (accState.textReader) {
                document.addEventListener("mouseover", handleTextReaderEvent);
                document.addEventListener("focusin", handleTextReaderEvent);
            } else {
                document.removeEventListener("mouseover", handleTextReaderEvent);
                document.removeEventListener("focusin", handleTextReaderEvent);
                if (hoverTimeout) clearTimeout(hoverTimeout);
                clearReaderHighlight();
                if (window.speechSynthesis) {
                    try { window.speechSynthesis.cancel(); } catch (e) { }
                }
            }

            if (shouldSave) {
                saveAccessibilityState();
            }
            updateCounter();
        }

        if (toggleBtn && panel) {
            toggleBtn.addEventListener("click", function (e) {
                e.stopPropagation();
                if (panel.classList.contains("active")) {
                    closePanel(false);
                } else {
                    openPanel();
                }
            });
        }

        if (closeBtn) {
            closeBtn.addEventListener("click", function () {
                closePanel(true);
            });
        }

        document.addEventListener("click", function (e) {
            if (!panel || !panel.classList.contains("active")) return;
            const clickedInsidePanel = panel.contains(e.target);
            const clickedToggle = toggleBtn && (e.target === toggleBtn || toggleBtn.contains(e.target));
            if (!clickedInsidePanel && !clickedToggle) {
                closePanel(false);
            }
        });

        document.addEventListener("keydown", function (e) {
            if (e.key === "Escape" && panel && panel.classList.contains("active")) {
                e.preventDefault();
                closePanel(true);
            }
        });

        document.querySelectorAll("[data-size]").forEach(btn => {
            btn.addEventListener("click", function () {
                if (!VALID_TEXT_SIZES.includes(this.dataset.size)) return;
                accState.textSize = this.dataset.size;
                syncControls();
                applyAccessibility(true);
                announceStatus("Tamaño de texto actualizado.");
            });
        });

        document.querySelectorAll("[data-line]").forEach(btn => {
            btn.addEventListener("click", function () {
                if (!VALID_LINE_SPACINGS.includes(this.dataset.line)) return;
                accState.lineSpacing = this.dataset.line;
                syncControls();
                applyAccessibility(true);
                announceStatus("Espaciado entre líneas actualizado.");
            });
        });

        const toggleMappings = [
            { id: "highContrast", key: "highContrast", label: "Alto contraste" },
            { id: "daltonism", key: "daltonism", label: "Modo daltonismo" },
            { id: "dyslexicFont", key: "dyslexicFont", label: "Fuente legible" },
            { id: "underlineLinks", key: "underlineLinks", label: "Subrayar enlaces" },
            { id: "textReader", key: "textReader", label: "Lector de texto" }
        ];

        toggleMappings.forEach(({ id, key, label }) => {
            const el = document.getElementById(id);
            if (!el) return;
            el.addEventListener("change", function () {
                accState[key] = Boolean(this.checked);
                applyAccessibility(true);
                announceStatus(label + (accState[key] ? " activado." : " desactivado."));
            });
        });

        if (resetBtn) {
            resetBtn.addEventListener("click", function () {
                accState = { ...DEFAULT_STATE };
                syncControls();
                applyAccessibility(true);
                announceStatus("Preferencias de accesibilidad restablecidas.");
            });
        }

        loadAccessibilityState();
        syncControls();
        applyAccessibility(false);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initAccessibility);
    } else {
        initAccessibility();
    }
})();
