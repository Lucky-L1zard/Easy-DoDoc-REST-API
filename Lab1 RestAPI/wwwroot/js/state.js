export const state = {
    documents: [],
    documentTypes: [],
    selectedTypeIds: new Set(),
    activeDetailsDocId: null,
    filters: {
        status: "ALL",
        search: ""
    },
    pagination: {
        documents: { page: 1, totalPages: 1, maxReturned: null, totalCount: null },
        types: { page: 1, totalPages: 1, maxReturned: null, totalCount: null }
    }
};

function getEl(id) {
    const el = document.getElementById(id);
    if (!el) {
        console.warn(`[DOM] Елемент з id="${id}" не знайдено в index.html`);
    }
    return el;
}

export const els = {
    alertBox: getEl("alertBox"),
    maxItemsBadge: getEl("maxItemsBadge"),
    totalCountBadge: getEl("totalCountBadge"),
    refreshAllBtn: getEl("refreshAllBtn"),

    tabBtns: document.querySelectorAll(".tab-btn"),
    tabDocumentsBtn: getEl("tabDocumentsBtn"),
    tabTypesBtn: getEl("tabTypesBtn"),
    documentsTab: getEl("documentsTab"),
    typesTab: getEl("typesTab"),

    // Documents
    docForm: getEl("documentForm"),
    docFormTitle: getEl("docFormTitle"),
    docSubmitBtn: getEl("docSubmitBtn"),
    docResetBtn: getEl("docResetBtn"),
    cancelDocEditBtn: getEl("cancelDocEditBtn"),
    docId: getEl("docId"),
    docTitle: getEl("docTitle"),
    docContent: getEl("docContent"),
    docCreatedAt: getEl("docCreatedAt"),
    docTypesCheckboxes: getEl("docTypesCheckboxes"),
    docStatusFilter: getEl("docStatusFilter"),
    docSearchInput: getEl("docSearchInput"),
    documentsTableBody: getEl("documentsTableBody"),
    docsCountLabel: getEl("docsCountLabel"),
    docDetailsCard: getEl("docDetailsCard"),
    docDetailsTitle: getEl("docDetailsTitle"),
    docDetailsBody: getEl("docDetailsBody"),
    closeDocDetailsBtn: getEl("closeDocDetailsBtn"),
    submitForReviewBtn: getEl("submitForReviewBtn"),
    toggleReviewFormBtn: getEl("toggleReviewFormBtn"),
    reviewForm: getEl("reviewForm"),
    reviewerNameInput: getEl("reviewerNameInput"),
    reviewDecisionSelect: getEl("reviewDecisionSelect"),
    reviewCommentInput: getEl("reviewCommentInput"),
    submitReviewBtn: getEl("submitReviewBtn"),
    reopenForm: getEl("reopenForm"),
    reopenReasonInput: getEl("reopenReasonInput"),
    reopenDocBtn: getEl("reopenDocBtn"),
    docReviewsList: getEl("docReviewsList"),
    prevDocsPageBtn: getEl("prevDocsPageBtn"),
    nextDocsPageBtn: getEl("nextDocsPageBtn"),
    docsPageInfo: getEl("docsPageInfo"),

    // Doc Types in Document Form
    prevFormDocTypesBtn: getEl("prevFormDocTypesBtn"),
    nextFormDocTypesBtn: getEl("nextFormDocTypesBtn"),
    formDocTypesPageInfo: getEl("formDocTypesPageInfo"),

    // Document Types
    typeForm: getEl("typeForm"),
    typeFormTitle: getEl("typeFormTitle"),
    typeSubmitBtn: getEl("typeSubmitBtn"),
    typeResetBtn: getEl("typeResetBtn"),
    cancelTypeEditBtn: getEl("cancelTypeEditBtn"),
    typeId: getEl("typeId"),
    typeName: getEl("typeName"),
    typeDescription: getEl("typeDescription"),
    typesTableBody: getEl("typesTableBody"),
    typesCountLabel: getEl("typesCountLabel"),
    typeDocsCard: getEl("typeDocsCard"),
    typeDocsTitle: getEl("typeDocsTitle"),
    typeDocsBody: getEl("typeDocsBody"),
    closeTypeDocsBtn: getEl("closeTypeDocsBtn"),
    prevTypesPageBtn: getEl("prevTypesPageBtn"),
    nextTypesPageBtn: getEl("nextTypesPageBtn"),
    typesPageInfo: getEl("typesPageInfo")
};

export function showAlert(message, type = "success") {
    if (!els.alertBox) {
        alert(message);
        return;
    }
    els.alertBox.textContent = message;
    els.alertBox.className = `alert alert-${type}`;
}

export function hideAlert() {
    if (!els.alertBox) return;
    els.alertBox.className = "alert hidden";
    els.alertBox.textContent = "";
}

export function reportError(context, err) {
    const details = err instanceof Error ? err.message : String(err);
    console.error(`[${context}]`, err);
    showAlert(`${context}: ${details}`, "error");
}

export function toLocalDateTimeInputValue(isoString) {
    const date = isoString ? new Date(isoString) : new Date();
    if (Number.isNaN(date.getTime())) return "";
    const offsetMs = date.getTimezoneOffset() * 60000;
    return new Date(date.getTime() - offsetMs).toISOString().slice(0, 16);
}

export function formatDisplayDate(isoString) {
    const date = new Date(isoString);
    if (Number.isNaN(date.getTime())) return isoString ?? "—";
    return date.toLocaleString("uk-UA");
}

export function parseIntHeader(headers, name) {
    const raw = headers.get(name);
    if (raw === null || raw === "") return null;
    const parsed = Number.parseInt(raw, 10);
    return Number.isNaN(parsed) ? null : parsed;
}
