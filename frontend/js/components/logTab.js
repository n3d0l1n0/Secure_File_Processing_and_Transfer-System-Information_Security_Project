import * as api from '../api/apiService.js';
import { createElement, createButton } from '../ui/domElements.js';

let logsContainer;

export async function refreshLogs() {
    if (!logsContainer) return;
    try {
        const logs = await api.getLogs();
        logsContainer.textContent = ''; 
        if (logs.length === 0) {
            const noLogsMessage = createElement('p', { textContent: 'Nema logova' });
            noLogsMessage.style.textAlign = 'center';
            noLogsMessage.style.color = '#888';
            logsContainer.appendChild(noLogsMessage);
            return;
        }

        logs.reverse().forEach(log => {
            const entry = createElement('div', { className: 'log-entry' });
            const header = createElement('div', { className: 'log-header' });
            const category = createElement('span', { className: 'log-category', textContent: log.Category || 'N/A' });
            const timestamp = createElement('span', { className: 'log-timestamp', textContent: new Date(log.Timestamp).toLocaleString('sr-RS') });
            header.append(category, timestamp);

            const action = createElement('div', { className: 'log-action' });
            const actionStrong = createElement('strong', { textContent: log.Action || 'N/A' });
            action.appendChild(actionStrong);
            
            const details = createElement('div', { className: 'log-details', textContent: log.Details || '' });
            
            entry.append(header, action, details);
            logsContainer.appendChild(entry);
        });
    } catch (error) {
        logsContainer.textContent = '';
        const errorMessage = createElement('p', { textContent: `Greška: ${error.message}` });
        errorMessage.style.color = 'red';
        logsContainer.appendChild(errorMessage);
    }
}

export function createLogsTab() {
    const card = createElement('div', { className: 'card' });
    const title = createElement('h2', { textContent: 'Logovi Aktivnosti' });
    
    const refreshBtn = createButton({
        text: 'Osveži Logove',
        className: 'btn-secondary',
        onClick: refreshLogs
    });

    logsContainer = createElement('div', { id: 'logsContainer', className: 'logs-container' });

    card.append(title, refreshBtn, logsContainer);
    return card;
}