import * as api from '../api/apiService.js';
import { showResult } from '../utils/helpers.js';
import { createElement, createInput, createButton, createSelect, createFormGroup } from '../ui/domElements.js';

export function createFswTab() {
    const card = createElement('div', { className: 'card' });
    const title = createElement('h2', { textContent: 'File System Watcher' });

    const statusIndicator = createElement('div', { className: 'status-indicator' });
    const statusDot = createElement('span', { id: 'fswStatus', className: 'status-dot' });
    const statusText = createElement('span', { id: 'fswStatusText', textContent: 'Zaustavljen' });
    statusIndicator.append(statusDot, statusText);
    
    const targetInput = createInput({ id: 'fswTarget', value: 'Target' });
    const outputInput = createInput({ id: 'fswOutput', value: 'X' });
    
    const algorithmSelect = createSelect({
        id: 'fswAlgorithm',
        options: [
            { value: 'A5/1', text: 'A5/1' },
            { value: 'OFB', text: 'OFB' },
            { value: 'XTEA', text: 'XTEA' }
        ],
        selectedValue: 'XTEA-OFB'
    });

    const keyInput = createInput({ id: 'fswKey', placeholder: 'Generišite ili unesite ključ' });
    const generateKeyBtn = createButton({
        text: 'Generiši Ključ',
        className: 'btn-secondary',
        onClick: async () => {
            const keySize = algorithmSelect.value === 'A5/1' ? 8 : 16;
            try {
                const data = await api.generateKey(keySize);
                keyInput.value = data.key;
                showResult(resultDiv, `Ključ uspešno generisan (${keySize * 8} bita)`, 'success');
            } catch (error) {
                showResult(resultDiv, 'Greška pri generisanju ključa: ' + error.message, 'error');
            }
        }
    });

    const keyInputGroup = createElement('div', { className: 'key-input-group' });
    keyInputGroup.append(keyInput, generateKeyBtn);
    
    const buttonGroup = createElement('div', { className: 'button-group' });
    const startBtn = createButton({
        text: 'Pokreni FSW',
        className: 'btn-success',
        onClick: async () => {
            if (!keyInput.value) {
                showResult(resultDiv, 'Molimo unesite ključ', 'error');
                return;
            }
            try {
                await api.startFSW(targetInput.value, outputInput.value, algorithmSelect.value, keyInput.value);
                statusDot.classList.add('active');
                statusText.textContent = 'Aktivan';
                showResult(resultDiv, `FSW pokrenut! Prati direktorijum: ${targetInput.value}`, 'success');
            } catch (error) {
                showResult(resultDiv, error.message, 'error');
            }
        }
    });
    const stopBtn = createButton({
        text: 'Zaustavi FSW',
        className: 'btn-danger',
        onClick: async () => {
            try {
                await api.stopFSW();
                statusDot.classList.remove('active');
                statusText.textContent = 'Zaustavljen';
                showResult(resultDiv, 'FSW zaustavljen', 'info');
            } catch (error) {
                showResult(resultDiv, error.message, 'error');
            }
        }
    });
    buttonGroup.append(startBtn, stopBtn);

    const resultDiv = createElement('div', { id: 'fswResult', className: 'result' });

    card.append(
        title,
        statusIndicator,
        createFormGroup('Target Direktorijum:', targetInput),
        createFormGroup('Output Direktorijum (X):', outputInput),
        createFormGroup('Algoritam:', algorithmSelect),
        createFormGroup('Ključ (Base64):', keyInputGroup),
        buttonGroup,
        resultDiv
    );

    return card;
}