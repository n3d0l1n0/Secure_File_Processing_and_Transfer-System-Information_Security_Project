import { createElement, createButton } from '../ui/domElements.js';

export function showResult(element, message, type) {
    element.className = `result show ${type}`;
    element.textContent = message;
}

export async function showConfirmModal(message) {
    return new Promise((resolve) => {
        const modal = createElement('div', { className: 'modal' });
        const modalContent = createElement('div', { className: 'modal-content', style: 'max-width: 400px; text-align: center;' });

        const text = createElement('p', { textContent: message, style: 'margin-bottom: 30px;' });

        const btnGroup = createElement('div', { className: 'button-group', style: 'justify-content: center;' });

        const confirmBtn = createButton({
            text: 'Da',
            className: 'btn-danger',
            onClick: () => {
                modal.remove();
                resolve(true);
            }
        });

        const cancelBtn = createButton({
            text: 'Ne',
            className: 'btn-secondary',
            onClick: () => {
                modal.remove();
                resolve(false);
            }
        });

        btnGroup.append(confirmBtn, cancelBtn);
        modalContent.append(text, btnGroup);
        modal.appendChild(modalContent);
        document.body.appendChild(modal);
    });
}

export function formatFileSize(bytes) {
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(2) + ' KB';
    if (bytes < 1024 * 1024 * 1024) return (bytes / (1024 * 1024)).toFixed(2) + ' MB';
    return (bytes / (1024 * 1024 * 1024)).toFixed(2) + ' GB';
}

export function formatDateTime(timestamp) {
    const date = new Date(timestamp);
    const now = new Date();
    const diffMs = now - date;
    const diffMins = Math.floor(diffMs / 60000);
    
    if (diffMins < 1) return 'upravo sad';
    if (diffMins < 60) return `pre ${diffMins} min`;
    if (diffMins < 1440) return `pre ${Math.floor(diffMins / 60)} h`;
    
    return date.toLocaleString('sr-RS', { 
        day: '2-digit', 
        month: '2-digit', 
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit'
    });
}