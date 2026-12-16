import {
    addDocumentReview,
    createDocument,
    createDocumentType,
    deleteDocument,
    deleteDocumentType,
    fetchDocumentById,
    fetchDocumentsByType,
    fetchDocumentsPaged,
    fetchDocumentTypesPaged,
    fetchTypesByDocument,
    reopenDocumentForRevision,
    submitDocumentForReview,
    updateDocument,
    updateDocumentType
} from "./api.js";
import {
    getSelectedTypeIdsFromForm,
    renderDocTypeCheckboxes,
    renderDocumentDetailsCard,
    renderDocumentsTable,
    renderTypeDocumentsCard,
    renderTypesTable,
    updateHeaderBadges
} from "./render.js";
import {
    els,
    hideAlert,
    parseIntHeader,
    reportError,
    showAlert,
    state,
    toLocalDateTimeInputValue
} from "./state.js";

const docTableHandlers = {
    onViewDetails: handleViewDocumentDetails,
    onEdit: handleStartEditDocument,
    onDelete: handleDeleteDocument
};

const typeTableHandlers = {
    onViewDocs: handleViewTypeDocuments,
    onEdit: handleStartEditType,
    onDelete: handleDeleteType
};

async function loadDocumentTypes(page = state.pagination.types.page) {
    const { data, headers } = await fetchDocumentTypesPaged(page);
    state.documentTypes = Array.isArray(data) ? data : [];

    const totalCount = parseIntHeader(headers, "X-Total-Count") ?? state.documentTypes.length;
    const maxReturned = parseIntHeader(headers, "X-Max-Returned-Items");
    const totalPages = parseIntHeader(headers, "X-Total-Pages")
        ?? (maxReturned ? Math.ceil(totalCount / maxReturned) : 1);
    const currentPage = parseIntHeader(headers, "X-Page") ?? page;

    state.pagination.types = {
        page: currentPage,
        totalPages,
        maxReturned,
        totalCount
    };

    updateHeaderBadges();
    renderTypesTable(typeTableHandlers);
    renderDocTypeCheckboxes();
}

async function loadDocuments(page = state.pagination.documents.page) {
    const { data, headers } = await fetchDocumentsPaged(page);
    state.documents = Array.isArray(data) ? data : [];

    const totalCount = parseIntHeader(headers, "X-Total-Count") ?? state.documents.length;
    const maxReturned = parseIntHeader(headers, "X-Max-Returned-Items");
    const totalPages = parseIntHeader(headers, "X-Total-Pages")
        ?? (maxReturned ? Math.ceil(totalCount / maxReturned) : 1);
    const currentPage = parseIntHeader(headers, "X-Page") ?? page;

    state.pagination.documents = {
        page: currentPage,
        totalPages,
        maxReturned,
        totalCount
    };

    updateHeaderBadges();
    renderDocumentsTable(docTableHandlers);
}

function resetDocumentForm() {
    state.selectedTypeIds.clear();
    if (els.docId) els.docId.value = "";
    if (els.docTitle) els.docTitle.value = "";
    if (els.docContent) els.docContent.value = "";
    if (els.docCreatedAt) els.docCreatedAt.value = toLocalDateTimeInputValue();
    if (els.docFormTitle) els.docFormTitle.textContent = "Створити документ";
    if (els.docSubmitBtn) els.docSubmitBtn.textContent = "Додати документ";
    if (els.cancelDocEditBtn) els.cancelDocEditBtn.classList.add("hidden");
    renderDocTypeCheckboxes();
}

function resetTypeForm() {
    if (els.typeId) els.typeId.value = "";
    if (els.typeName) els.typeName.value = "";
    if (els.typeDescription) els.typeDescription.value = "";
    if (els.typeFormTitle) els.typeFormTitle.textContent = "Створити тип документа";
    if (els.typeSubmitBtn) els.typeSubmitBtn.textContent = "Додати тип";
    if (els.cancelTypeEditBtn) els.cancelTypeEditBtn.classList.add("hidden");
}

function switchTab(tabName) {
    els.tabBtns.forEach(btn => {
        btn.classList.toggle("active", btn.dataset.tab === tabName);
    });
    if (els.documentsTab) els.documentsTab.classList.toggle("active", tabName === "documents");
    if (els.typesTab) els.typesTab.classList.toggle("active", tabName === "types");
    updateHeaderBadges();
}

async function refreshDocumentDetailsIfOpen(docId) {
    const isOpen = els.docDetailsCard && !els.docDetailsCard.classList.contains("hidden");
    if (!isOpen) return;

    if (docId && state.activeDetailsDocId === docId) {
        const [doc, types] = await Promise.all([
            fetchDocumentById(docId),
            fetchTypesByDocument(docId)
        ]);
        renderDocumentDetailsCard(doc, types);
    } else {
        state.activeDetailsDocId = null;
        els.docDetailsCard.classList.add("hidden");
    }
}

async function handleDocumentSubmit(event) {
    event.preventDefault();
    event.stopPropagation();
    hideAlert();

    const id = els.docId?.value.trim() || "";

    try {
        const title = els.docTitle?.value.trim() || "";
        const content = els.docContent?.value.trim() || "";
        const rawDate = els.docCreatedAt?.value || "";
        const typeIds = getSelectedTypeIdsFromForm();

        if (!title) {
            throw new Error("Поле «Назва документа» не може бути порожнім.");
        }
        if (!content) {
            throw new Error("Поле «Вміст документа» не може бути порожнім.");
        }

        const parsedDate = new Date(rawDate);
        if (!rawDate || Number.isNaN(parsedDate.getTime())) {
            throw new Error("Вкажіть коректну дату та час створення.");
        }

        const payload = {
            title,
            content,
            createdAt: parsedDate.toISOString(),
            typeIds
        };

        if (id) {
            await updateDocument(id, payload);
            showAlert("Документ успішно оновлено.");
        } else {
            await createDocument(payload);
            showAlert("Документ успішно створено.");
        }

        resetDocumentForm();
        await Promise.all([loadDocuments(), loadDocumentTypes()]);
        await refreshDocumentDetailsIfOpen(id || null);
    } catch (err) {
        reportError(id ? "Помилка оновлення документа" : "Помилка створення документа", err);
    }
}

async function handleStartEditDocument(id) {
    hideAlert();
    try {
        const [doc, docTypes] = await Promise.all([
            fetchDocumentById(id),
            fetchTypesByDocument(id)
        ]);

        if (!doc || !doc.id) {
            throw new Error("Сервер повернув порожні дані документа.");
        }

        if (els.docId) els.docId.value = doc.id;
        if (els.docTitle) els.docTitle.value = doc.title ?? "";
        if (els.docContent) els.docContent.value = doc.content ?? "";
        if (els.docCreatedAt) els.docCreatedAt.value = toLocalDateTimeInputValue(doc.createdAt);
        if (els.docFormTitle) els.docFormTitle.textContent = "Редагувати документ";
        if (els.docSubmitBtn) els.docSubmitBtn.textContent = "Зберегти зміни";
        if (els.cancelDocEditBtn) els.cancelDocEditBtn.classList.remove("hidden");

        const assignedIds = (docTypes.length ? docTypes : (doc.types || doc.documentTypes || []))
            .map(t => String(t.id));
        state.selectedTypeIds = new Set(assignedIds);
        renderDocTypeCheckboxes();

        switchTab("documents");
        els.docTitle?.focus();
    } catch (err) {
        reportError("Помилка завантаження документа для редагування", err);
    }
}

async function handleViewDocumentDetails(id) {
    hideAlert();
    try {
        const [doc, types] = await Promise.all([
            fetchDocumentById(id),
            fetchTypesByDocument(id)
        ]);
        state.activeDetailsDocId = doc.id;
        renderDocumentDetailsCard(doc, types);
    } catch (err) {
        reportError("Помилка отримання деталей документа", err);
    }
}

async function handleSubmitForReview() {
    hideAlert();
    if (!state.activeDetailsDocId) return;

    try {
        await submitDocumentForReview(state.activeDetailsDocId);
        showAlert("Документ подано на погодження (InReview).");
        await Promise.all([loadDocuments(), refreshDocumentDetailsIfOpen(state.activeDetailsDocId)]);
    } catch (err) {
        reportError("Помилка подання документа на погодження", err);
    }
}

async function handleReviewSubmit(event) {
    event.preventDefault();
    hideAlert();
    if (!state.activeDetailsDocId) return;

    try {
        const reviewerName = els.reviewerNameInput?.value.trim() || "";
        const decision = els.reviewDecisionSelect?.value || "Approved";
        const comment = els.reviewCommentInput?.value.trim() || "";

        if (!reviewerName) {
            throw new Error("Вкажіть ім'я рецензента.");
        }

        await addDocumentReview(state.activeDetailsDocId, {
            reviewerName,
            decision,
            comment
        });

        showAlert(`Рецензію збережено (${decision}).`);
        if (els.reviewerNameInput) els.reviewerNameInput.value = "";
        if (els.reviewCommentInput) els.reviewCommentInput.value = "";
        await Promise.all([loadDocuments(), refreshDocumentDetailsIfOpen(state.activeDetailsDocId)]);
    } catch (err) {
        reportError("Помилка додавання рецензії", err);
    }
}

async function handleReopenSubmit(event) {
    event.preventDefault();
    hideAlert();
    if (!state.activeDetailsDocId) return;

    try {
        const reason = els.reopenReasonInput?.value.trim() || "";
        await reopenDocumentForRevision(state.activeDetailsDocId, reason);
        showAlert("Документ повернуто на доопрацювання (Draft).");
        if (els.reopenReasonInput) els.reopenReasonInput.value = "";
        await Promise.all([loadDocuments(), refreshDocumentDetailsIfOpen(state.activeDetailsDocId)]);
    } catch (err) {
        reportError("Помилка повернення документа на доопрацювання", err);
    }
}

async function handleDeleteDocument(id, title) {
    hideAlert();
    try {
        await deleteDocument(id);
        showAlert(`Документ «${title}» видалено.`);
        if (state.activeDetailsDocId === id) {
            state.activeDetailsDocId = null;
            els.docDetailsCard?.classList.add("hidden");
        }
        if (els.docId?.value === id) {
            resetDocumentForm();
        }
        await Promise.all([loadDocuments(), loadDocumentTypes()]);
    } catch (err) {
        reportError("Помилка видалення документа", err);
    }
}

async function handleTypeSubmit(event) {
    event.preventDefault();
    hideAlert();

    const id = els.typeId?.value.trim() || "";
    const payload = {
        name: els.typeName?.value.trim() || "",
        description: els.typeDescription?.value.trim() || ""
    };

    try {
        if (id) {
            await updateDocumentType(id, payload);
            showAlert("Тип документа успішно оновлено.");
        } else {
            await createDocumentType(payload);
            showAlert("Тип документа успішно створено.");
        }
        resetTypeForm();
        await Promise.all([loadDocumentTypes(), loadDocuments()]);
    } catch (err) {
        reportError(id ? "Помилка оновлення типу документа" : "Помилка створення типу документа", err);
    }
}

function handleStartEditType(type) {
    hideAlert();
    if (els.typeId) els.typeId.value = type.id;
    if (els.typeName) els.typeName.value = type.name;
    if (els.typeDescription) els.typeDescription.value = type.description || "";
    if (els.typeFormTitle) els.typeFormTitle.textContent = "Редагувати тип документа";
    if (els.typeSubmitBtn) els.typeSubmitBtn.textContent = "Зберегти зміни";
    if (els.cancelTypeEditBtn) els.cancelTypeEditBtn.classList.remove("hidden");
    switchTab("types");
    els.typeName?.focus();
}

async function handleDeleteType(id, name) {
    hideAlert();
    try {
        await deleteDocumentType(id);
        showAlert(`Тип документа «${name}» видалено.`);
        if (els.typeId?.value === id) {
            resetTypeForm();
        }
        els.typeDocsCard?.classList.add("hidden");
        await Promise.all([loadDocumentTypes(), loadDocuments()]);
    } catch (err) {
        reportError("Помилка видалення типу документа", err);
    }
}

async function handleViewTypeDocuments(type) {
    hideAlert();
    try {
        const docs = await fetchDocumentsByType(type.id);
        renderTypeDocumentsCard(type, docs);
    } catch (err) {
        reportError("Помилка отримання документів за типом", err);
    }
}

async function refreshAll() {
    hideAlert();
    const results = await Promise.allSettled([loadDocumentTypes(), loadDocuments()]);
    const failed = results
        .map((res, idx) => ({ res, label: idx === 0 ? "типів документів" : "документів" }))
        .filter(item => item.res.status === "rejected");

    if (failed.length > 0) {
        failed.forEach(item => {
            console.error(`[Завантаження ${item.label}]`, item.res.reason);
        });
        const messages = failed
            .map(item => `${item.label}: ${item.res.reason?.message || item.res.reason}`)
            .join(" | ");
        showAlert(`Помилка завантаження даних з API — ${messages}`, "error");
    }
}

window.addEventListener("unhandledrejection", event => {
    console.error("[Необроблена помилка Promise]", event.reason);
    showAlert(`Неочікувана помилка: ${event.reason?.message || event.reason}`, "error");
});

window.addEventListener("error", event => {
    console.error("[Помилка скрипта]", event.error || event.message);
});

function on(el, eventName, handler) {
    if (el) {
        el.addEventListener(eventName, handler);
    }
}

document.addEventListener("DOMContentLoaded", () => {
    if (els.docCreatedAt) {
        els.docCreatedAt.value = toLocalDateTimeInputValue();
    }

    els.tabBtns.forEach(btn => {
        btn.addEventListener("click", () => switchTab(btn.dataset.tab));
    });

    on(els.refreshAllBtn, "click", refreshAll);

    on(els.docForm, "submit", handleDocumentSubmit);
    on(els.docResetBtn, "click", () => setTimeout(resetDocumentForm, 0));
    on(els.cancelDocEditBtn, "click", resetDocumentForm);
    on(els.closeDocDetailsBtn, "click", () => {
        state.activeDetailsDocId = null;
        els.docDetailsCard?.classList.add("hidden");
    });

    on(els.submitForReviewBtn, "click", handleSubmitForReview);
    on(els.toggleReviewFormBtn, "click", () => {
        els.reviewForm?.classList.toggle("hidden");
    });
    on(els.reviewForm, "submit", handleReviewSubmit);
    on(els.reopenForm, "submit", handleReopenSubmit);

    on(els.docStatusFilter, "change", () => {
        state.filters.status = els.docStatusFilter.value;
        renderDocumentsTable(docTableHandlers);
    });

    on(els.docSearchInput, "input", () => {
        state.filters.search = els.docSearchInput.value;
        renderDocumentsTable(docTableHandlers);
    });

    on(els.prevFormDocTypesBtn, "click", async () => {
        if (state.pagination.types.page > 1) {
            try {
                hideAlert();
                await loadDocumentTypes(state.pagination.types.page - 1);
            } catch (err) {
                reportError("Помилка переходу на попередню сторінку типів у формі", err);
            }
        }
    });

    on(els.nextFormDocTypesBtn, "click", async () => {
        if (state.pagination.types.page < state.pagination.types.totalPages) {
            try {
                hideAlert();
                await loadDocumentTypes(state.pagination.types.page + 1);
            } catch (err) {
                reportError("Помилка переходу на наступну сторінку типів у формі", err);
            }
        }
    });

    on(els.typeForm, "submit", handleTypeSubmit);
    on(els.typeResetBtn, "click", () => setTimeout(resetTypeForm, 0));
    on(els.cancelTypeEditBtn, "click", resetTypeForm);
    on(els.closeTypeDocsBtn, "click", () => els.typeDocsCard?.classList.add("hidden"));

    on(els.prevDocsPageBtn, "click", async () => {
        if (state.pagination.documents.page > 1) {
            try {
                hideAlert();
                await loadDocuments(state.pagination.documents.page - 1);
            } catch (err) {
                reportError("Помилка переходу на попередню сторінку документів", err);
            }
        }
    });

    on(els.nextDocsPageBtn, "click", async () => {
        if (state.pagination.documents.page < state.pagination.documents.totalPages) {
            try {
                hideAlert();
                await loadDocuments(state.pagination.documents.page + 1);
            } catch (err) {
                reportError("Помилка переходу на наступну сторінку документів", err);
            }
        }
    });

    on(els.prevTypesPageBtn, "click", async () => {
        if (state.pagination.types.page > 1) {
            try {
                hideAlert();
                await loadDocumentTypes(state.pagination.types.page - 1);
            } catch (err) {
                reportError("Помилка переходу на попередню сторінку типів", err);
            }
        }
    });

    on(els.nextTypesPageBtn, "click", async () => {
        if (state.pagination.types.page < state.pagination.types.totalPages) {
            try {
                hideAlert();
                await loadDocumentTypes(state.pagination.types.page + 1);
            } catch (err) {
                reportError("Помилка переходу на наступну сторінку типів", err);
            }
        }
    });

    refreshAll();
});
