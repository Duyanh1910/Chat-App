(() => {
    const form = document.querySelector("[data-database-export-form]");
    if (!(form instanceof HTMLFormElement)) {
        return;
    }

    const modes = [...form.querySelectorAll("[data-export-mode]")];
    const rows = [...form.querySelectorAll("[data-table-row]")];
    const submit = form.querySelector("[data-export-submit]");
    const toggleAll = form.querySelector("[data-toggle-all]");

    const exportsEntireDatabase = () => {
        const checkedMode = modes.find((mode) => mode.checked);
        return checkedMode?.value === "true";
    };

    const updateRow = (row) => {
        const exportTable = row.querySelector("[data-export-table]");
        const excludeData = row.querySelector("[data-exclude-data]");
        if (!(exportTable instanceof HTMLInputElement) ||
            !(excludeData instanceof HTMLInputElement)) {
            return;
        }

        if (exportsEntireDatabase()) {
            exportTable.checked = true;
            exportTable.disabled = true;
            excludeData.disabled = false;
            return;
        }

        exportTable.disabled = false;
        excludeData.disabled = !exportTable.checked;
        if (!exportTable.checked) {
            excludeData.checked = false;
        }
    };

    const updateMasterSelection = () => {
        if (!(toggleAll instanceof HTMLInputElement)) {
            return;
        }

        const selectedRows = rows.filter((row) => {
            const exportTable = row.querySelector("[data-export-table]");
            return exportTable instanceof HTMLInputElement &&
                exportTable.checked;
        }).length;

        toggleAll.disabled = exportsEntireDatabase();
        toggleAll.checked = rows.length > 0 && selectedRows === rows.length;
        toggleAll.indeterminate =
            selectedRows > 0 && selectedRows < rows.length;
    };

    const updateAllRows = () => {
        rows.forEach(updateRow);
        updateMasterSelection();
    };

    modes.forEach((mode) => {
        mode.addEventListener("change", updateAllRows);
    });

    rows.forEach((row) => {
        const exportTable = row.querySelector("[data-export-table]");
        exportTable?.addEventListener("change", () => {
            updateRow(row);
            updateMasterSelection();
        });
    });

    toggleAll?.addEventListener("change", () => {
        if (!(toggleAll instanceof HTMLInputElement) ||
            exportsEntireDatabase()) {
            return;
        }

        rows.forEach((row) => {
            const exportTable = row.querySelector("[data-export-table]");
            if (exportTable instanceof HTMLInputElement) {
                exportTable.checked = toggleAll.checked;
            }
            updateRow(row);
        });
        updateMasterSelection();
    });

    form.querySelector("[data-select-all]")?.addEventListener("click", () => {
        if (exportsEntireDatabase()) {
            return;
        }

        rows.forEach((row) => {
            const exportTable = row.querySelector("[data-export-table]");
            if (exportTable instanceof HTMLInputElement) {
                exportTable.checked = true;
            }
            updateRow(row);
        });
        updateMasterSelection();
    });

    form.querySelector("[data-clear-selection]")?.addEventListener(
        "click",
        () => {
            if (exportsEntireDatabase()) {
                return;
            }

            rows.forEach((row) => {
                const exportTable = row.querySelector("[data-export-table]");
                if (exportTable instanceof HTMLInputElement) {
                    exportTable.checked = false;
                }
                updateRow(row);
            });
            updateMasterSelection();
        });

    form.querySelector("[data-clear-excludes]")?.addEventListener(
        "click",
        () => {
            rows.forEach((row) => {
                const excludeData = row.querySelector("[data-exclude-data]");
                if (excludeData instanceof HTMLInputElement) {
                    excludeData.checked = false;
                }
            });
        });

    form.addEventListener("submit", () => {
        if (submit instanceof HTMLButtonElement) {
            submit.disabled = true;
            submit.textContent = "Đang export…";
        }
    });

    updateAllRows();
})();
