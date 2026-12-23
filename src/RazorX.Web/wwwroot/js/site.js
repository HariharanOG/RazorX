/**
 * site.js: the app's only hand-written JavaScript.
 *
 * htmx handles requests and DOM swaps declaratively; this file covers the few behaviours htmx
 * attributes can't express on their own:
 *
 *   1. Theme   - light/dark toggle, persisted in localStorage.
 *   2. Modal   - open the shared <dialog> when content lands in #modal-content; close on demand.
 *   3. Toasts  - show daisyUI alerts when the server sends HX-Trigger: {"showToast": {...}}.
 *   4. Errors  - feedback for failed requests; show error pages on boosted navigation.
 *
 * Everything uses event delegation on `document`, so it keeps working for content htmx swaps in later
 * (no re-binding needed). Loaded with `defer` from App.razor, after htmx.
 */
(() => {
  "use strict";

  const root = document.documentElement;

  // ===============================================================================================
  // 1. Theme
  // The initial theme is applied by an inline script in App.razor (before first paint).
  // ===============================================================================================

  /** Flips data-theme on <html> when any [data-theme-toggle] element is clicked, and remembers it. */
  document.addEventListener("click", (event) => {
    if (!event.target.closest("[data-theme-toggle]")) return;
    const next = root.getAttribute("data-theme") === "dark" ? "light" : "dark";
    root.setAttribute("data-theme", next);
    try { localStorage.setItem("theme", next); } catch { /* storage unavailable (private mode) */ }
  });

  // ===============================================================================================
  // 2. Modal
  // Markup lives in MainLayout.razor: <dialog id="modal"> containing <div id="modal-content">.
  // ===============================================================================================

  /**
   * Looks up the shared dialog. With hx-boost the <body> content is replaced on navigation,
   * so the element is fetched fresh each time rather than cached.
   * @returns {HTMLDialogElement | null}
   */
  const modal = () => document.getElementById("modal");

  /** Opens the dialog whenever htmx swaps a fragment into #modal-content, then focuses [autofocus]. */
  document.addEventListener("htmx:afterSwap", (event) => {
    if (event.detail.target.id === "modal-content") {
      const dialog = modal();
      if (dialog && !dialog.open) dialog.showModal();
      dialog?.querySelector("[autofocus]")?.focus();
    }
  });

  /** Server-initiated close: HX-Trigger: closeModal (see HtmxResponseAppExtensions.CloseModal). */
  document.addEventListener("closeModal", () => modal()?.close());

  /** Client-side close: any element with [data-close-modal] (Cancel buttons, the X). */
  document.addEventListener("click", (event) => {
    if (event.target.closest("[data-close-modal]")) modal()?.close();
  });

  // ===============================================================================================
  // 3. Toasts
  // Container: <div id="toasts"> in MainLayout.razor (kept across navigation by hx-preserve).
  // ===============================================================================================

  /**
   * daisyUI classes per level. Full class names are spelled out (not built by concatenation) so
   * Tailwind's scanner finds them in this file and keeps them in the CSS build.
   * @type {Record<string, string>}
   */
  const toastClasses = {
    info: "alert alert-info",
    success: "alert alert-success",
    warning: "alert alert-warning",
    error: "alert alert-error",
  };

  /**
   * Shows a toast that fades out after 4 seconds.
   * @param {string} message - Plain text (inserted with textContent, so it can't inject HTML).
   * @param {"info" | "success" | "warning" | "error"} [level="info"] - Visual style (see ToastLevel.cs).
   */
  function showToast(message, level = "info") {
    const container = document.getElementById("toasts");
    if (!container || !message) return;

    const toast = document.createElement("div");
    toast.className = `${toastClasses[level] ?? toastClasses.info} shadow-lg transition-opacity duration-300`;
    toast.setAttribute("role", level === "error" ? "alert" : "status");
    toast.textContent = message;
    container.appendChild(toast);

    setTimeout(() => {
      toast.classList.add("opacity-0");
      setTimeout(() => toast.remove(), 300); // after the fade-out transition
    }, 4000);
  }

  /** Server-initiated toast: HX-Trigger: {"showToast": {"message": "...", "level": "success"}}. */
  document.addEventListener("showToast", (event) => showToast(event.detail.message, event.detail.level));

  // ===============================================================================================
  // 4. Errors
  // App.razor's htmx config treats 4xx/5xx (except 422) as errors that are not swapped.
  // ===============================================================================================

  /**
   * Boosted navigation (clicking a normal link) to a 404/500 should still show that error page,
   * just like a regular page load would, instead of silently doing nothing.
   */
  document.addEventListener("htmx:beforeSwap", (event) => {
    if (event.detail.boosted && event.detail.xhr.status >= 400) {
      event.detail.shouldSwap = true;
      event.detail.isError = false;
    }
  });

  /** Failed fragment requests get a generic toast, unless the server already sent a specific one. */
  document.addEventListener("htmx:responseError", (event) => {
    const trigger = event.detail.xhr.getResponseHeader("HX-Trigger") ?? "";
    if (!trigger.includes("showToast")) {
      showToast(`Something went wrong (${event.detail.xhr.status}). Please try again.`, "error");
    }
  });

  /** The request never reached the server (offline, server down, DNS...). */
  document.addEventListener("htmx:sendError", () => {
    showToast("Can't reach the server. Check your connection and try again.", "error");
  });

  // ===============================================================================================
  // Public API: lets inline handlers or the browser console call app.showToast("Hi", "success").
  // ===============================================================================================
  window.app = { showToast };
})();
