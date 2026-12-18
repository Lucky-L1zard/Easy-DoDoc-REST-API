import { els, formatDisplayDate, state } from "./state.js";

function normalizeStatusName(status) {
    if (typeof status === "number") {
        const map = { 0: "Draft", 1: "InReview", 2: "Approved", 3: "Rejected" };
        return map[status] ?? String(status);
    }
    return status || "Draft";
}

function normalizeDecisionName(decision) {
    if (typeof decision === "number") {
        return decision === 1 ? "Approved" : decision === 2 ? "Rejected" : String(decision);
    }
    return decision || "Approved";
}

function createStatusBadge(status) {
    const name = normalizeStatusName(status);
    const span = document.createElement("span");
    span.className = `status-badge status-${name.toLowerCase()}`;
    span.textContent = name;
    return span;
}

export function updateHeaderBadges() {
    const activeTab = document.querySelector(".tab-btn.active")?.dataset.tab || "documents";
    const currentMeta = activeTab === "types" ? state.pagination.types : state.pagination.documents;
    const fallbackMeta = activeTab === "types" ? state.pagination.documents : state.pagination.types;

    const maxReturned = currentMeta.maxReturned ?? fallbackMeta.maxReturned;
    const totalCount = currentMeta.totalCount;

    els.maxItemsBadge.textContent = maxReturned !== null
        ? `Max items: ${maxReturned}`
        : "Max items: —";

    if (totalCount !== null) {
        els.totalCountBadge.textContent = `Total in DB: ${totalCount}`;
        els.totalCountBadge.classList.remove("hidden");
    } else {
        els.totalCountBadge.classList.add("hidden");
    }
}

function formatCountLabel(shownCount, meta, entityLabel) {
    if (meta.totalCount !== null && meta.totalCount > 0) {
        const limitPart = meta.maxReturned !== null ? ` (ліміт: ${meta.maxReturned})` : "";
        return `Показано ${shownCount} на стор. ${meta.page} із ${meta.totalCount} ${entityLabel}${limitPart}`;
    }
    return `Відображено елементів: ${shownCount}`;
}

function renderLimitBanner(container, meta, entityPlural) {
    const existing = container.querySelector(".limit-banner");
    if (existing) existing.remove();

    const isLimited = meta.totalCount !== null && meta.maxReturned !== null && meta.totalCount > meta.maxReturned;
    if (!isLimited) return;

    const banner = document.createElement("div");
    banner.className = "alert alert-warning limit-banner";
    banner.textContent = `У базі даних ${meta.totalCount} ${entityPlural}, діє ліміт MaxReturnedItems = ${meta.maxReturned}. Переглядайте всі записи сторінка за сторінкою (сторінка ${meta.page} із ${Math.max(meta.totalPages, 1)}).`;
    container.prepend(banner);
}

export function renderPaginationControls(meta, prevBtn, nextBtn, infoEl) {
    const totalPages = Math.max(meta.totalPages || 0, 1);
    infoEl.textContent = `Сторінка ${meta.page} із ${totalPages}`;
    prevBtn.disabled = meta.page <= 1;
    nextBtn.disabled = (meta.totalPages || 0) === 0 || meta.page >= meta.totalPages;
}

export function renderDocTypeCheckboxes() {
    if (!els.docTypesCheckboxes) return;
    els.docTypesCheckboxes.innerHTML = "";

    const typeMeta = state.pagination.types;
    if (els.formDocTypesPageInfo && els.prevFormDocTypesBtn && els.nextFormDocTypesBtn) {
        renderPaginationControls(
            typeMeta,
            els.prevFormDocTypesBtn,
            els.nextFormDocTypesBtn,
            els.formDocTypesPageInfo
        );
    }

    if (state.documentTypes.length === 0) {
        const empty = document.createElement("span");
        empty.className = "muted";
        empty.textContent = "На цій сторінці немає типів. Перемкніть сторінку або створіть тип у вкладці «Типи документів».";
        els.docTypesCheckboxes.appendChild(empty);
        return;
    }

    state.documentTypes.forEach(type => {
        const typeKey = String(type.id);
        const label = document.createElement("label");
        label.className = "checkbox-item";

        const checkbox = document.createElement("input");
        checkbox.type = "checkbox";
        checkbox.value = type.id;
        checkbox.checked = state.selectedTypeIds.has(typeKey);

        checkbox.addEventListener("change", () => {
            if (checkbox.checked) {
                state.selectedTypeIds.add(typeKey);
            } else {
                state.selectedTypeIds.delete(typeKey);
            }
        });

        const text = document.createElement("span");
        text.textContent = type.name;

        label.appendChild(checkbox);
        label.appendChild(text);
        els.docTypesCheckboxes.appendChild(label);
    });
}

export function getSelectedTypeIdsFromForm() {
    const ids = new Set(state.selectedTypeIds);
    if (els.docTypesCheckboxes) {
        const checkedBoxes = els.docTypesCheckboxes.querySelectorAll('input[type="checkbox"]:checked');
        checkedBoxes.forEach(cb => ids.add(String(cb.value)));
    }
    return Array.from(ids);
}



function getFilteredDocuments() {
    const statusFilter = state.filters.status || "ALL";
    const query = (state.filters.search || "").trim().toLowerCase();

    return state.documents.filter(doc => {
        const docStatus = normalizeStatusName(doc.status);
        const matchesStatus = statusFilter === "ALL" || docStatus === statusFilter;
        const matchesSearch = !query || (doc.title || "").toLowerCase().includes(query);
        return matchesStatus && matchesSearch;
    });
}

export function renderDocumentsTable(handlers) {
    const meta = state.pagination.documents;
    const filteredDocs = getFilteredDocuments();
    els.docsCountLabel.textContent = formatCountLabel(filteredDocs.length, meta, "документів");

    const listCard = els.documentsTableBody.closest(".card");
    if (listCard) {
        renderLimitBanner(listCard, meta, "документів");
    }

    renderPaginationControls(meta, els.prevDocsPageBtn, els.nextDocsPageBtn, els.docsPageInfo);
    els.documentsTableBody.innerHTML = "";

    if (filteredDocs.length === 0) {
        const tr = document.createElement("tr");
        const td = document.createElement("td");
        td.colSpan = 5;
        td.className = "muted center";
        td.textContent = "Документів за заданими умовами немає.";
        tr.appendChild(td);
        els.documentsTableBody.appendChild(tr);
        return;
    }

    filteredDocs.forEach(doc => {
        const tr = document.createElement("tr");
        tr.dataset.docId = doc.id;

        const tdTitle = document.createElement("td");
        const strongTitle = document.createElement("strong");
        strongTitle.textContent = doc.title;
        tdTitle.appendChild(strongTitle);

        const tdStatus = document.createElement("td");
        tdStatus.appendChild(createStatusBadge(doc.status));

        const tdDate = document.createElement("td");
        tdDate.textContent = formatDisplayDate(doc.createdAt);

        const tdTypes = document.createElement("td");
        const typesList = doc.types || doc.documentTypes || [];
        if (typesList.length === 0) {
            const span = document.createElement("span");
            span.className = "muted";
            span.textContent = "Без типів";
            tdTypes.appendChild(span);
        } else {
            typesList.forEach(t => {
                const tag = document.createElement("span");
                tag.className = "tag";
                tag.textContent = t.name;
                tdTypes.appendChild(tag);
            });
        }

        const tdActions = document.createElement("td");
        const actionsDiv = document.createElement("div");
        actionsDiv.className = "actions-cell";

        const detailsBtn = document.createElement("button");
        detailsBtn.type = "button";
        detailsBtn.className = "btn btn-secondary btn-sm";
        detailsBtn.textContent = "Деталі";
        detailsBtn.addEventListener("click", () => handlers.onViewDetails(doc.id));

        const editBtn = document.createElement("button");
        editBtn.type = "button";
        editBtn.className = "btn btn-primary btn-sm";
        editBtn.textContent = "Змінити";
        editBtn.addEventListener("click", () => handlers.onEdit(doc.id));

        const deleteBtn = document.createElement("button");
        deleteBtn.type = "button";
        deleteBtn.className = "btn btn-danger btn-sm";
        deleteBtn.textContent = "Видалити";
        deleteBtn.addEventListener("click", () => handlers.onDelete(doc.id, doc.title));

        actionsDiv.appendChild(detailsBtn);
        actionsDiv.appendChild(editBtn);
        actionsDiv.appendChild(deleteBtn);
        tdActions.appendChild(actionsDiv);

        tr.appendChild(tdTitle);
        tr.appendChild(tdStatus);
        tr.appendChild(tdDate);
        tr.appendChild(tdTypes);
        tr.appendChild(tdActions);
        els.documentsTableBody.appendChild(tr);
    });
}

export function renderTypesTable(handlers) {
    const meta = state.pagination.types;
    els.typesCountLabel.textContent = formatCountLabel(state.documentTypes.length, meta, "типів");

    const listCard = els.typesTableBody.closest(".card");
    if (listCard) {
        renderLimitBanner(listCard, meta, "типів");
    }

    renderPaginationControls(meta, els.prevTypesPageBtn, els.nextTypesPageBtn, els.typesPageInfo);
    els.typesTableBody.innerHTML = "";

    if (state.documentTypes.length === 0) {
        const tr = document.createElement("tr");
        const td = document.createElement("td");
        td.colSpan = 3;
        td.className = "muted center";
        td.textContent = "Типів документів на цій сторінці немає.";
        tr.appendChild(td);
        els.typesTableBody.appendChild(tr);
        return;
    }

    state.documentTypes.forEach(type => {
        const tr = document.createElement("tr");

        const tdName = document.createElement("td");
        const strongName = document.createElement("strong");
        strongName.textContent = type.name;
        tdName.appendChild(strongName);

        const tdDesc = document.createElement("td");
        tdDesc.textContent = type.description || "—";

        const tdActions = document.createElement("td");
        const actionsDiv = document.createElement("div");
        actionsDiv.className = "actions-cell";

        const docsBtn = document.createElement("button");
        docsBtn.type = "button";
        docsBtn.className = "btn btn-secondary btn-sm";
        docsBtn.textContent = "Документи";
        docsBtn.addEventListener("click", () => handlers.onViewDocs(type));

        const editBtn = document.createElement("button");
        editBtn.type = "button";
        editBtn.className = "btn btn-primary btn-sm";
        editBtn.textContent = "Змінити";
        editBtn.addEventListener("click", () => handlers.onEdit(type));

        const deleteBtn = document.createElement("button");
        deleteBtn.type = "button";
        deleteBtn.className = "btn btn-danger btn-sm";
        deleteBtn.textContent = "Видалити";
        deleteBtn.addEventListener("click", () => handlers.onDelete(type.id, type.name));

        actionsDiv.appendChild(docsBtn);
        actionsDiv.appendChild(editBtn);
        actionsDiv.appendChild(deleteBtn);
        tdActions.appendChild(actionsDiv);

        tr.appendChild(tdName);
        tr.appendChild(tdDesc);
        tr.appendChild(tdActions);
        els.typesTableBody.appendChild(tr);
    });
}

export function renderDocumentDetailsCard(doc, types) {
    els.docDetailsTitle.textContent = `Документ: ${doc.title}`;
    els.docDetailsBody.innerHTML = "";

    const pId = document.createElement("p");
    pId.innerHTML = "<strong>ID:</strong> ";
    pId.appendChild(document.createTextNode(doc.id));

    const pStatus = document.createElement("p");
    pStatus.innerHTML = "<strong>Статус:</strong> ";
    pStatus.appendChild(createStatusBadge(doc.status));

    const pDate = document.createElement("p");
    pDate.innerHTML = "<strong>Дата створення:</strong> ";
    pDate.appendChild(document.createTextNode(formatDisplayDate(doc.createdAt)));

    const pContent = document.createElement("p");
    pContent.className = "pre-wrap";
    pContent.innerHTML = "<strong>Вміст:</strong>\n";
    pContent.appendChild(document.createTextNode(doc.content));

    const pTypes = document.createElement("p");
    pTypes.innerHTML = "<strong>Пов'язані типи:</strong> ";
    if (types.length === 0) {
        const span = document.createElement("span");
        span.className = "muted";
        span.textContent = "Відсутні";
        pTypes.appendChild(span);
    } else {
        types.forEach(t => {
            const tag = document.createElement("span");
            tag.className = "tag";
            tag.textContent = t.name;
            pTypes.appendChild(tag);
        });
    }

    els.docDetailsBody.append(pId, pStatus, pDate, pContent, pTypes);
    renderReviewsList(doc.reviews || []);
    els.docDetailsCard.classList.remove("hidden");
}

function renderReviewsList(reviews) {
    if (!els.docReviewsList) return;
    els.docReviewsList.innerHTML = "";

    if (!reviews || reviews.length === 0) {
        const p = document.createElement("p");
        p.className = "muted";
        p.textContent = "Рецензій ще немає.";
        els.docReviewsList.appendChild(p);
        return;
    }

    const ul = document.createElement("ul");
    ul.className = "reviews-list";
    reviews.forEach(rev => {
        const li = document.createElement("li");
        const decision = normalizeDecisionName(rev.decision);
        const commentPart = rev.comment ? ` — «${rev.comment}»` : "";
        li.textContent = `${rev.reviewerName} [${decision}]${commentPart}`;
        ul.appendChild(li);
    });
    els.docReviewsList.appendChild(ul);
}

export function renderTypeDocumentsCard(type, docs) {
    els.typeDocsTitle.textContent = `Документи типу «${type.name}»`;
    els.typeDocsBody.innerHTML = "";

    if (docs.length === 0) {
        const p = document.createElement("p");
        p.className = "muted";
        p.textContent = "До цього типу наразі не прив'язано жодного документа.";
        els.typeDocsBody.appendChild(p);
    } else {
        const ul = document.createElement("ul");
        docs.forEach(d => {
            const li = document.createElement("li");
            li.textContent = `${d.title} (${formatDisplayDate(d.createdAt)})`;
            ul.appendChild(li);
        });
        els.typeDocsBody.appendChild(ul);
    }

    els.typeDocsCard.classList.remove("hidden");
}
