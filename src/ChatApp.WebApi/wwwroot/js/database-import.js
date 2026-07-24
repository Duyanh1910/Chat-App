(() => {
    const dialog = document.querySelector("[data-import-result-dialog]");
    if (dialog instanceof HTMLDialogElement && !dialog.open) {
        dialog.showModal();
    }

    const form = document.querySelector("[data-database-import-form]");
    if (!(form instanceof HTMLFormElement)) {
        return;
    }

    form.addEventListener("submit", () => {
        const submit = form.querySelector("[data-import-submit]");
        if (submit instanceof HTMLButtonElement) {
            submit.disabled = true;
            submit.textContent = "Đang import…";
        }
    });
})();
