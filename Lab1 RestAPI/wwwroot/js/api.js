const API_BASE = "/api";

async function parseErrorMessage(response) {
    const rawText = await response.text().catch(() => "");
    if (!rawText) {
        return `HTTP ${response.status} ${response.statusText || ""}`.trim();
    }

    try {
        const data = JSON.parse(rawText);
        if (typeof data === "string") return data;
        if (data.error) return data.error;
        if (data.detail) return data.detail;
        if (data.errors) {
            const details = Object.entries(data.errors)
                .map(([field, msgs]) => `${field}: ${Array.isArray(msgs) ? msgs.join(", ") : msgs}`)
                .join("; ");
            return data.title ? `${data.title} (${details})` : details;
        }
        if (data.title) return data.title;
        return JSON.stringify(data);
    } catch {
        const firstLine = rawText.split(/\r?\n/).find(line => line.trim().length > 0);
        return firstLine ? firstLine.trim() : `HTTP ${response.status}`;
    }
}

export async function apiRequest(path, options = {}) {
    const config = {
        headers: {
            "Accept": "application/json",
            ...(options.body ? { "Content-Type": "application/json" } : {}),
            ...(options.headers || {})
        },
        ...options
    };

    let response;
    try {
        response = await fetch(`${API_BASE}${path}`, config);
    } catch (networkErr) {
        throw new Error(`Мережева помилка або сервер недоступний (${networkErr.message || networkErr})`);
    }

    if (!response.ok) {
        const errorMsg = await parseErrorMessage(response);
        throw new Error(`[${response.status}] ${errorMsg}`);
    }

    if (response.status === 204) {
        return { data: null, headers: response.headers };
    }

    const rawText = await response.text();
    if (!rawText) {
        return { data: null, headers: response.headers };
    }

    try {
        const data = JSON.parse(rawText);
        return { data, headers: response.headers };
    } catch {
        throw new Error(`Некоректний JSON у відповіді сервера: ${rawText.slice(0, 200)}`);
    }
}

// --- DocumentTypes ---

export async function fetchDocumentTypesPaged(page = 1) {
    return apiRequest(`/DocumentTypes/paged?page=${page}`);
}

export async function createDocumentType(payload) {
    return apiRequest("/DocumentTypes", {
        method: "POST",
        body: JSON.stringify(payload)
    });
}

export async function updateDocumentType(id, payload) {
    return apiRequest(`/DocumentTypes/${id}`, {
        method: "PUT",
        body: JSON.stringify(payload)
    });
}

export async function deleteDocumentType(id) {
    return apiRequest(`/DocumentTypes/${id}`, {
        method: "DELETE"
    });
}

export async function fetchDocumentsByType(typeId) {
    const { data } = await apiRequest(`/DocumentTypes/${typeId}/documents`);
    return Array.isArray(data) ? data : [];
}

// --- Documents & Workflow ---

export async function fetchDocumentsPaged(page = 1) {
    return apiRequest(`/Documents/paged?page=${page}`);
}

export async function fetchDocumentById(id) {
    const { data } = await apiRequest(`/Documents/${id}`);
    return data;
}

export async function fetchTypesByDocument(id) {
    const { data } = await apiRequest(`/Documents/${id}/types`);
    return Array.isArray(data) ? data : [];
}

export async function createDocument(payload) {
    return apiRequest("/Documents", {
        method: "POST",
        body: JSON.stringify(payload)
    });
}

export async function updateDocument(id, payload) {
    return apiRequest(`/Documents/${id}`, {
        method: "PUT",
        body: JSON.stringify(payload)
    });
}

export async function deleteDocument(id) {
    return apiRequest(`/Documents/${id}`, {
        method: "DELETE"
    });
}

export async function submitDocumentForReview(id) {
    return apiRequest(`/Documents/${id}/submit-review`, {
        method: "POST"
    });
}

export async function addDocumentReview(id, payload) {
    return apiRequest(`/Documents/${id}/reviews`, {
        method: "POST",
        body: JSON.stringify(payload)
    });
}

export async function reopenDocumentForRevision(id, reason) {
    return apiRequest(`/Documents/${id}/reopen`, {
        method: "POST",
        body: JSON.stringify({ reason })
    });
}
