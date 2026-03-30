import { createTabs } from './ui/tabs.js';
import { createElement } from './ui/domElements.js';
import { createEncryptionTab } from './components/encryptionTab.js';
import { createDecryptionTab } from './components/decryptionTab.js';
import { createFswTab } from './components/fswTab.js';
import { createTcpTab } from './components/tcpTab.js';
import { createLogsTab, refreshLogs } from './components/logTab.js';

function buildHeader() {
    const header = createElement('header');
    const subtitle = createElement('p', { className: 'subtitle', textContent: 'Zaštita Informacija projekat 2025/2026' });

    header.append(subtitle);
    return header;
}

document.addEventListener('DOMContentLoaded', () => {
    const appRoot = document.getElementById('app-root');
    appRoot.classList.add('container');

    const header = buildHeader();
    
    const tabConfigs = [
        { id: 'encryption', name: 'Enkriptovanje', content: createEncryptionTab },
        { id: 'decryption', name: 'Dekriptovanje', content: createDecryptionTab },
        { id: 'fsw', name: 'File System Watcher', content: createFswTab },
        { id: 'tcp', name: 'TCP Transfer', content: createTcpTab },
        { id: 'logs', name: 'Logovi', content: createLogsTab, onActivate: refreshLogs }
    ];

    const tabContentContainer = createElement('div');
    const tabs = createTabs(tabConfigs, tabContentContainer);

    appRoot.append(header, tabs, tabContentContainer);

    setInterval(() => {
        const activeTab = tabContentContainer.querySelector('.tab-content.active');
        if (activeTab && activeTab.id === 'logs') {
            refreshLogs();
        }
    }, 5000);
});