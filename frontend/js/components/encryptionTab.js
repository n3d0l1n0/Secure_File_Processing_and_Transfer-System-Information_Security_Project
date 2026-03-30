import * as api from '../api/apiService.js';
import { showResult } from '../utils/helpers.js';
import { createElement, createInput, createButton, createSelect, createFormGroup } from '../ui/domElements.js';

export function createEncryptionTab() {
    const card = createElement('div', { className: 'card' });
    const title = createElement('h2', { textContent: 'Enkriptovanje Fajla' });

    const algorithmSelect = createSelect({
        id: 'encAlgorithm',
        options: [
            { value: 'A5/1', text: 'A5/1 (64-bit ključ)' },
            { value: 'OFB', text: 'OFB (128-bit ključ)' },
            { value: 'XTEA', text: 'XTEA (128-bit ključ)' }
        ]
    });

    const keyInput = createInput({ id: 'encKey', placeholder: 'Generišite ili unesite ključ' });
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

    const fileInput = createInput({ id: 'encFile', type: 'file' });

    const encryptBtn = createButton({
        text: 'Enkriptuj Fajl',
        className: 'btn-primary',
        onClick: async () => {
            if (!keyInput.value || !fileInput.files[0]) {
                showResult(resultDiv, 'Molimo unesite ključ i izaberite fajl', 'error');
                return;
            }

            const requiredSize = algorithmSelect.value === 'A5/1' ? 8 : 16;
            const finalKey = keyInput.value;  
                      
            const formData = new FormData();
            formData.append('file', fileInput.files[0]);
            formData.append('algorithm', algorithmSelect.value);
            formData.append('key', finalKey); 

            try {
                showResult(resultDiv, 'Enkriptovanje u toku...', 'info');
                const blob = await api.encryptFile(formData);
                const url = window.URL.createObjectURL(blob);
                const a = createElement('a');
                a.href = url;
                a.download = fileInput.files[0].name + '.encrypted';
                a.click();
                window.URL.revokeObjectURL(url);
                showResult(resultDiv, `Fajl uspešno enkriptovan! Algoritam: ${algorithmSelect.value}`, 'success');
            } catch (error) {
                showResult(resultDiv, error.message, 'error');
            }
        }
    });
    
    const resultDiv = createElement('div', { id: 'encResult', className: 'result' });

    card.append(
        title,
        createFormGroup('Izaberite Algoritam:', algorithmSelect),
        createFormGroup('Ključ (Base64):', keyInputGroup, 'A5/1 zahteva 8 bajtova (64 bita), XTEA/OFB zahteva 16 bajtova (128 bita)'),
        createFormGroup('Izaberite Fajl:', fileInput),
        encryptBtn,
        resultDiv
    );

    return card;
}

const convertAndValidateKey = (rawKey, requiredBytes) => {
    try {
        const decoded = atob(rawKey);
        if (decoded.length === requiredBytes) return rawKey;
    } catch (e) { }

    const encoder = new TextEncoder();
    const keyBytes = encoder.encode(rawKey);

    if (keyBytes.length !== requiredBytes) {
        throw new Error(`Ključ mora imati tačno ${requiredBytes} karaktera (trenutno ima ${keyBytes.length}).`);
    }
    return btoa(String.fromCharCode(...keyBytes));
};