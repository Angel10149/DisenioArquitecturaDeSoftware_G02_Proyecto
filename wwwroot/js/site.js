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

// ===== MÓDULO CENTRALIZADO DE VALIDACIÓN FRONTEND EN VIVO =====
(function () {
    "use strict";

    if (window.__mkgFormValidationInitialized) return;
    window.__mkgFormValidationInitialized = true;

    const PESOS_RUC = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
    const PREFIJOS_RUC = ["10", "15", "16", "17", "20"];

    function esRucPeruanoValido(ruc) {
        const v = (ruc || "").trim();
        if (!/^[0-9]{11}$/.test(v)) return false;
        if (!PREFIJOS_RUC.includes(v.slice(0, 2))) return false;
        if (new Set(v).size <= 1) return false;
        let suma = 0;
        for (let i = 0; i < 10; i++) suma += parseInt(v[i], 10) * PESOS_RUC[i];
        const comp = 11 - (suma % 11);
        const digito = comp === 10 ? 0 : (comp === 11 ? 1 : comp);
        return parseInt(v[10], 10) === digito;
    }

    function esTelefonoValido(tel) {
        const v = (tel || "").trim();
        if (!/^\+?(?=(?:[^\d]*\d){7,15}[^\d]*$)[0-9\-\s]+$/.test(v)) return false;
        const dig = v.replace(/\D/g, "");
        if (dig.length < 7 || dig.length > 15) return false;
        if (new Set(dig).size <= 1) return false;
        const local = dig.startsWith("51") && dig.length >= 9 ? dig.slice(2) : dig;
        if (local.length >= 7 && new Set(local).size <= 1) return false;
        return true;
    }

    function esCorreoValido(correo) {
        const v = (correo || "").trim();
        if (!/^[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,10}$/.test(v)) return false;
        const [local, dom] = v.split("@");
        if (!local || !dom || local.length < 2 || local.startsWith(".") || local.endsWith(".") || local.includes("..")) return false;
        const localAlnum = local.replace(/[^A-Za-z0-9]/g, "");
        if (localAlnum.length === 0 || (localAlnum.length >= 4 && new Set(localAlnum.toLowerCase()).size <= 1)) return false;
        if (dom.startsWith(".") || dom.endsWith(".") || dom.includes("..")) return false;
        const domPrincipal = dom.split(".")[0];
        if (!domPrincipal || !/[A-Za-z]/.test(domPrincipal)) return false;
        if (domPrincipal.length >= 4 && new Set(domPrincipal.toLowerCase()).size <= 1) return false;
        return true;
    }

    function esTextoSignificativo(texto, minLen, minLetras) {
        const v = (texto || "").trim();
        if (v.length < minLen) return false;
        const letras = (v.match(/[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ]/g) || []).join("");
        if (letras.length < minLetras) return false;
        if (/(.)\1{3,}/.test(v)) return false;
        if (letras.length >= 4 && new Set(letras.toLowerCase()).size < 2) return false;
        const palabras = v.match(/[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ]+/g) || [];
        for (const p of palabras) {
            if (p.length >= 5) {
                if (!/[aeiouáéíóúüAEIOUÁÉÍÓÚÜ]/.test(p)) return false;
                if (/[^aeiouáéíóúüAEIOUÁÉÍÓÚÜ]{5,}/.test(p)) return false;
            }
            if (p.length >= 8 && new Set(p.toLowerCase()).size <= 3) return false;
        }
        return true;
    }

    function esCodigoProductoValido(cod) {
        const v = (cod || "").trim();
        if (v.length < 3 || v.length > 20) return false;
        if (!/^[A-Za-z0-9\-_]+$/.test(v)) return false;
        if (/(.)\1{4,}/.test(v)) return false;
        const alnum = v.replace(/[^A-Za-z0-9]/g, "");
        if (alnum.length < 2) return false;
        if (alnum.length >= 8 && new Set(alnum.toUpperCase()).size <= 3) return false;
        return true;
    }

    function validarCampo(input, form) {
        const rule = input.dataset.valRule;
        if (!rule) return "";
        const raw = input.value || "";
        if (raw.length > 0 && /^\s/.test(raw)) {
            return "No se permiten espacios al inicio.";
        }
        const val = raw.trim();
        const opcional = input.dataset.valOptional === "true";

        if (!val) {
            return opcional ? "" : (input.dataset.valRequiredMsg || "Este campo es obligatorio.");
        }

        switch (rule) {
            case "codigo-producto":
                return esCodigoProductoValido(val) ? "" : "Ingrese un código/SKU válido (3 a 20 caracteres alfanuméricos o guiones, sin secuencias repetitivas).";
            case "nombre-producto":
                return esTextoSignificativo(val, 2, 2) ? "" : "Ingrese un nombre de producto descriptivo válido, sin secuencias repetitivas ni aleatorias.";
            case "nombre-categoria":
                return /^[a-zA-Z0-9áéíóúÁÉÍÓÚñÑ\s\-]+$/.test(val) && esTextoSignificativo(val, 3, 3) ? "" : "Ingrese un nombre de categoría válido (mín. 3 letras, sin secuencias repetitivas ni aleatorias).";
            case "texto-descriptivo":
                return esTextoSignificativo(val, 5, 4) ? "" : "Debe contener al menos 5 caracteres con texto legible válido.";
            case "razon-social":
                return /^[a-zA-Z0-9áéíóúÁÉÍÓÚñÑ\s.\-&]+$/.test(val) && esTextoSignificativo(val, 4, 3) ? "" : "Ingrese una razón social válida (mín. 4 caracteres, con letras reales y sin secuencias aleatorias).";
            case "contacto":
                return /^[a-zA-ZáéíóúÁÉÍÓÚñÑ\s.]+$/.test(val) && esTextoSignificativo(val, 3, 3) ? "" : "Ingrese un nombre de contacto válido (solo letras y espacios, sin repeticiones).";
            case "ruc":
                return esRucPeruanoValido(val) ? "" : "Ingrese un RUC peruano válido de 11 dígitos (prefijo y dígito verificador SUNAT).";
            case "telefono":
                return esTelefonoValido(val) ? "" : "Ingrese un teléfono válido (7 a 15 dígitos reales, sin dígitos repetidos).";
            case "correo":
                return esCorreoValido(val) ? "" : "Ingrese un correo electrónico válido (ej. usuario@empresa.com).";
            case "direccion":
                return esTextoSignificativo(val, 5, 3) ? "" : "Ingrese una dirección válida (mín. 5 caracteres y al menos 3 letras).";
            case "select-positivo":
                return parseInt(val, 10) > 0 ? "" : (input.dataset.valRequiredMsg || "Seleccione una opción válida.");
            case "cantidad-positiva": {
                const n = parseInt(val, 10);
                if (isNaN(n) || n <= 0) return "La cantidad debe ser mayor a 0.";
                const sugEl = form.querySelector('[name="cantidadSugerida"]');
                const motEl = form.querySelector('[name="motivo"]');
                if (input.name === "cantidadRequerida" && sugEl) {
                    const sug = parseInt(sugEl.value || "0", 10);
                    if (sug > 0 && n > sug * 5) {
                        const motVal = motEl ? motEl.value.trim() : "";
                        if (!esTextoSignificativo(motVal, 10, 6)) {
                            return `La cantidad requerida (${n}) supera ampliamente la sugerida (${sug}). Ingrese un motivo justificativo válido (mín. 10 caracteres).`;
                        }
                    }
                }
                return "";
            }
            case "fecha-requerimiento": {
                const partes = val.split("-");
                if (partes.length !== 3) return "Ingrese una fecha válida.";
                const anio = parseInt(partes[0], 10);
                if (isNaN(anio) || anio < 2024 || anio > 2100) return "La fecha requerida debe estar entre hoy y los próximos 365 días.";
                const fecha = new Date(anio, parseInt(partes[1], 10) - 1, parseInt(partes[2], 10));
                const hoy = new Date();
                hoy.setHours(0, 0, 0, 0);
                const max = new Date(hoy);
                max.setDate(max.getDate() + 365);
                if (fecha < hoy || fecha > max) return "La fecha requerida debe estar entre hoy y los próximos 365 días.";
                return "";
            }
            case "serie-boleta":
                return /^B[0-9]{3}$/.test(val) ? "" : "La serie de boleta debe tener formato B001.";
            case "serie-factura":
                return /^F[0-9]{3}$/.test(val) ? "" : "La serie de factura debe tener formato F001.";
            case "igv": {
                const n = parseFloat(val);
                return (!isNaN(n) && n >= 0 && n <= 30) ? "" : "El IGV debe estar entre 0% y 30%.";
            }
            default:
                return "";
        }
    }

    function mostrarErrorCampo(input, mensaje) {
        let msgEl = input.parentElement ? input.parentElement.querySelector(".field-validation-msg") : null;
        if (!msgEl) {
            msgEl = document.createElement("span");
            msgEl.className = "field-validation-msg";
            msgEl.setAttribute("role", "alert");
            input.insertAdjacentElement("afterend", msgEl);
        }
        if (mensaje) {
            input.classList.add("input-invalid");
            input.classList.remove("input-valid");
            input.setAttribute("aria-invalid", "true");
            msgEl.textContent = mensaje;
            msgEl.style.display = "block";
        } else {
            input.classList.remove("input-invalid");
            if (input.value.trim() !== "") input.classList.add("input-valid");
            else input.classList.remove("input-valid");
            input.removeAttribute("aria-invalid");
            msgEl.textContent = "";
            msgEl.style.display = "none";
        }
    }

    function initFormValidations() {
        document.querySelectorAll('form[data-live-validate="true"]').forEach(form => {
            const fields = Array.from(form.querySelectorAll("[data-val-rule]"));
            const submitBtn = form.querySelector('button[type="submit"]');

            function actualizarEstadoBoton() {
                if (!submitBtn) return;
                const hayErrorVisible = fields.some(f => f.classList.contains("input-invalid"));
                submitBtn.disabled = hayErrorVisible;
            }

            fields.forEach(field => {
                const evt = field.tagName === "SELECT" ? "change" : "input";
                const validarEste = () => {
                    const msg = validarCampo(field, form);
                    mostrarErrorCampo(field, msg);
                    if (field.name === "cantidadSugerida" || field.name === "motivo") {
                        const reqEl = form.querySelector('[name="cantidadRequerida"]');
                        if (reqEl && reqEl.value.trim() !== "") {
                            mostrarErrorCampo(reqEl, validarCampo(reqEl, form));
                        }
                    }
                    actualizarEstadoBoton();
                };
                field.addEventListener(evt, validarEste);
                field.addEventListener("blur", validarEste);
            });

            form.addEventListener("submit", function (e) {
                let primerInvalido = null;
                fields.forEach(field => {
                    const msg = validarCampo(field, form);
                    mostrarErrorCampo(field, msg);
                    if (msg && !primerInvalido) primerInvalido = field;
                });
                actualizarEstadoBoton();
                if (primerInvalido) {
                    e.preventDefault();
                    primerInvalido.focus();
                }
            });
        });
    }

    function esCampoTextoSinEspacioInicial(el) {
        if (!el) return false;
        if (el.tagName === "TEXTAREA") return true;
        if (el.tagName !== "INPUT") return false;
        const tipo = (el.type || "text").toLowerCase();
        return tipo === "text" || tipo === "email" || tipo === "tel" || tipo === "search" || tipo === "url";
    }

    function esCampoSinEspacios(el) {
        if (!el) return false;
        const rule = el.dataset ? (el.dataset.valRule || "") : "";
        const name = (el.name || "").toLowerCase();
        if (["ruc", "correo", "codigo-producto", "serie-boleta", "serie-factura"].includes(rule)) return true;
        if (["ruc", "correo", "email", "numerodocumento", "codigobarras", "serieboleta", "seriefactura"].includes(name)) return true;
        return false;
    }

    function initBloqueoEspaciosIniciales() {
        document.addEventListener("keydown", function (e) {
            const el = e.target;
            if (!esCampoTextoSinEspacioInicial(el)) return;
            if (e.key !== " " && e.code !== "Space") return;

            if (esCampoSinEspacios(el)) {
                e.preventDefault();
                return;
            }

            const start = typeof el.selectionStart === "number" ? el.selectionStart : 0;
            const antesDelCursor = (el.value || "").slice(0, start);
            if (start === 0 || antesDelCursor.trim() === "") {
                e.preventDefault();
            }
        });

        document.addEventListener("input", function (e) {
            const el = e.target;
            if (!esCampoTextoSinEspacioInicial(el)) return;
            const original = el.value || "";
            if (!original) return;

            let limpio = esCampoSinEspacios(el)
                ? original.replace(/\s+/g, "")
                : original.replace(/^\s+/, "");

            if (limpio !== original) {
                const pos = typeof el.selectionStart === "number" ? el.selectionStart : limpio.length;
                const diff = original.length - limpio.length;
                el.value = limpio;
                if (typeof el.setSelectionRange === "function") {
                    const nuevaPos = Math.max(0, pos - diff);
                    try { el.setSelectionRange(nuevaPos, nuevaPos); } catch (_) { }
                }
            }
        }, true);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", function () {
            initBloqueoEspaciosIniciales();
            initFormValidations();
        });
    } else {
        initBloqueoEspaciosIniciales();
        initFormValidations();
    }
})();
