import * as api from '../api/apiService.js';
import { showResult } from '../utils/helpers.js';
import { createElement, createInput, createButton, createFormGroup } from '../ui/domElements.js';
import { showConfirmModal, formatFileSize, formatDateTime} from '../utils/helpers.js';

export function createTcpTab() {
    const card = createElement('div', { className: 'card' });
    const mainTitle = createElement('h2', { textContent: 'TCP File Transfer' });
    
    const resultDiv = createElement('div', { id: 'tcpResult', className: 'result' });

    const serverSection = createElement('div', { className: 'tcp-section' });
    const serverTitle = createElement('h3', { textContent: 'Server (Prijem)' });
    
    const serverStatusIndicator = createElement('div', { className: 'status-indicator' });
    const serverStatusDot = createElement('span', { id: 'tcpServerStatus', className: 'status-dot' });
    const serverStatusText = createElement('span', { id: 'tcpServerStatusText', textContent: 'Zaustavljen' });
    serverStatusIndicator.append(serverStatusDot, serverStatusText);

    const serverPortInput = createInput({ id: 'tcpServerPort', type: 'number', value: '8888', placeholder: 'Port (npr. 8888)' });
    const serverKeyInput = createInput({ id: 'tcpServerKey', placeholder: 'Ključ za automatsku dekripciju:' });
    
    const serverButtons = createElement('div', { className: 'button-group' });
    const startServerBtn = createButton({
        text: 'Pokreni Server',
        className: 'btn-success',
        onClick: async () => {
            if (!serverKeyInput.value) {
                showResult(resultDiv, 'Molimo unesite ključ za automatsku dekripciju', 'error');
                return;
            }
            try {
                await api.startTcpServer(serverPortInput.value, serverKeyInput.value);
                serverStatusDot.classList.add('active');
                serverStatusText.textContent = `Aktivan (Port ${serverPortInput.value})`;
                showResult(resultDiv, `TCP server pokrenut na portu ${serverPortInput.value} sa automatskom dekripcijom`, 'success');
                
                startPollingReceivedFiles();
            } catch (error) {
                showResult(resultDiv, error.message, 'error');
            }
        }
    });
    
    const stopServerBtn = createButton({
        text: 'Zaustavi Server',
        className: 'btn-danger',
        onClick: async () => {
            try {
                await api.stopTcpServer();
                serverStatusDot.classList.remove('active');
                serverStatusText.textContent = 'Zaustavljen';
                showResult(resultDiv, 'TCP server zaustavljen', 'info');
                
                stopPollingReceivedFiles();
            } catch (error) {
                showResult(resultDiv, + error.message, 'error');
            }
        }
    });
    
    serverButtons.append(startServerBtn, stopServerBtn);
    
    serverSection.append(
        serverTitle,
        serverStatusIndicator,
        createFormGroup('Port:', serverPortInput),
        createFormGroup('Ključ za dekripciju:', serverKeyInput),
        serverButtons
    );

    const receivedSection = createElement('div', { className: 'tcp-section' });
    const receivedHeader = createElement('div', { className: 'section-header' });
    const receivedTitle = createElement('h3', { textContent: 'Primljeni Fajlovi (Dekriptovani)' });
    
    const receivedActions = createElement('div', { className: 'button-group' });
    const refreshReceivedBtn = createButton({
        text: 'Osveži',
        className: 'btn-secondary btn-small',
        onClick: () => loadReceivedFiles(receivedContainer)
    });
    
    const clearAllBtn = createButton({
        text: 'Obriši Sve',
        className: 'btn-danger btn-small',
        onClick: async () => {
            const confirmed = await showConfirmModal('Da li ste sigurni da želite da obrišete sve primljene fajlove?');
            if (!confirmed) return;
            try {
                await api.clearReceivedFiles();
                showResult(resultDiv, 'Svi fajlovi obrisani', 'success');
                loadReceivedFiles(receivedContainer);
            } catch (error) {
                showResult(resultDiv, + error.message, 'error');
            }
        }
    });
    
    receivedActions.append(refreshReceivedBtn, clearAllBtn);
    receivedHeader.append(receivedTitle, receivedActions);
    
    const receivedContainer = createElement('div', { id: 'receivedFilesContainer', className: 'received-files-container' });
    
    receivedSection.append(receivedHeader, receivedContainer);

    const clientSection = createElement('div', { className: 'tcp-section' });
    const clientTitle = createElement('h3', { textContent: 'Client (Slanje)' });
    const hostInput = createInput({ id: 'tcpHost', value: 'localhost', placeholder: 'IP adresa ili hostname' });
    const portInput = createInput({ id: 'tcpPort', type: 'number', value: '8888', placeholder: 'Port' });
    const fileInput = createInput({ id: 'tcpFile', type: 'file' });
    
    const sendFileBtn = createButton({
        text: 'Pošalji Enkriptovan Fajl',
        className: 'btn-primary',
        onClick: async () => {
            if (!fileInput.files[0]) {
                showResult(resultDiv, 'Molimo izaberite fajl', 'error');
                return;
            }
            const formData = new FormData();
            formData.append('file', fileInput.files[0]);
            formData.append('host', hostInput.value);
            formData.append('port', portInput.value);
            
            try {
                showResult(resultDiv, 'Slanje fajla...', 'info');
                await api.sendFile(formData);
                showResult(resultDiv, `Fajl poslat na ${hostInput.value}:${portInput.value}`, 'success');
                fileInput.value = '';
            } catch (error) {
                showResult(resultDiv, + error.message, 'error');
            }
        }
    });
    
    clientSection.append(
        clientTitle,
        createFormGroup('Host:', hostInput),
        createFormGroup('Port:', portInput),
        createFormGroup('Enkriptovan Fajl:', fileInput),
        sendFileBtn
    );

    card.append(mainTitle, serverSection, createElement('hr'), receivedSection, createElement('hr'), clientSection, resultDiv);
    
    loadReceivedFiles(receivedContainer);
    
    return card;
}

let pollingInterval = null;

function startPollingReceivedFiles() {
    const container = document.getElementById('receivedFilesContainer');
    if (!container) return;
    
    if (pollingInterval) clearInterval(pollingInterval);
    
    pollingInterval = setInterval(() => {
        loadReceivedFiles(container);
    }, 2000); 
}

function stopPollingReceivedFiles() {
    if (pollingInterval) {
        clearInterval(pollingInterval);
        pollingInterval = null;
    }
}

async function loadReceivedFiles(container) {
    try {
        const data = await api.getReceivedFiles();        
        const decryptedFiles = data.files.filter(f => !f.isEncrypted);
        
        container.innerHTML = '';

        decryptedFiles.forEach(file => {
            const fileCard = createElement('div', { className: 'received-file-card' });
                        
            const fileInfo = createElement('div', { className: 'file-info' });
            const fileName = createElement('div', { className: 'file-name', textContent: file.fileName });
            const fileMeta = createElement('div', { className: 'file-meta' });
            const fileSize = createElement('span', { className: 'file-size', textContent: formatFileSize(file.size) });
            const fileTime = createElement('span', { className: 'file-time', textContent: formatDateTime(file.timestamp) });
            fileMeta.append(fileSize, ' • ', fileTime);
            fileInfo.append(fileName, fileMeta);
            
            const fileActions = createElement('div', { className: 'file-actions' });

            const metadataBtn = createButton({
                text: 'Metadata',
                className: 'btn-info btn-small',
                onClick: () => showMetadataModal(file.fileName)
            });
            
            const downloadBtn = createButton({
                text: 'Preuzmi',
                className: 'btn-secondary btn-small',
                onClick: async () => {
                    try {
                        const blob = await api.downloadReceivedFile(file.fileName);
                        const url = window.URL.createObjectURL(blob);
                        const a = createElement('a');
                        a.href = url;
                        a.download = file.fileName;
                        a.click();
                        window.URL.revokeObjectURL(url);
                    } catch (error) {
                        alert('Greška: ' + error.message);
                    }
                }
            });
            
            const deleteBtn = createButton({
                text: 'Obriši',
                className: 'btn-danger btn-small',
                onClick: async () => {
                    const confirmed = await showConfirmModal('Da li ste sigurni da želite da obrišete primljeni fajl?');
                    if (!confirmed) return;
                    try {
                        await api.deleteReceivedFile(file.fileName);
                        loadReceivedFiles(container);
                    } catch (error) {
                        alert('Greška: ' + error.message);
                    }
                }
            });
            
            fileActions.append(metadataBtn, downloadBtn, deleteBtn);
            fileCard.append(fileInfo, fileActions);
            container.appendChild(fileCard);
        });
        
    } catch (error) 
    {
    }
}

async function showMetadataModal(fileName) {
    const modal = createElement('div', { className: 'modal' });
    const modalContent = createElement('div', { className: 'modal-content' });
    
    const closeBtn = createButton({
        text: 'Zatvori',
        className: 'btn-secondary btn-small',
        onClick: () => modal.remove()
    });
    closeBtn.style.float = 'right';

    const title = createElement('h3', { textContent: 'Metapodaci Fajla' });
    const subtitle = createElement('p', { textContent: `Fajl: ${fileName}` });
    subtitle.style.color = '#7f8c8d';

    modalContent.append(closeBtn, title, subtitle);
    modal.appendChild(modalContent);
    document.body.appendChild(modal);

    try {
        const data = await api.getReceivedFileMetadata(fileName);
        
        const metadataTable = createElement('table', { className: 'metadata-table' });
        const rows = [
            ['Originalni Naziv', data.metadata.originalFileName],
            ['Veličina', `${data.metadata.fileSize} bytes`],
            ['Datum Kreiranja', data.metadata.creationTime ? new Date(data.metadata.creationTime).toLocaleString('sr-RS') : 'N/A'],
            ['Algoritam Enkripcije', data.metadata.encryptionAlgorithm],
            ['Hash Algoritam', data.metadata.hashAlgorithm],
            ['Validnost Hash-a', data.hashVerification.isValid ? 'Validan' : 'Nevalidan']
        ];

        rows.forEach(([key, value]) => {
            const tr = createElement('tr');
            const tdKey = createElement('td', { textContent: key, className: 'metadata-key' });
            const tdVal = createElement('td', { textContent: value });
            tr.append(tdKey, tdVal);
            metadataTable.appendChild(tr);
        });

        const statusDiv = createElement('div', { 
            className: data.hashVerification.isValid ? 'hash-valid' : 'hash-invalid',
            textContent: data.hashVerification.isValid ? 'Uspešno primljen header' : 'Neuspešno primljen header'
        });

        modalContent.append(metadataTable, statusDiv);
    } catch (error) {
        const errorMsg = createElement('p', { textContent: `Greška: ${error.message}` });
        errorMsg.style.color = 'red';
        modalContent.appendChild(errorMsg);
    }
}