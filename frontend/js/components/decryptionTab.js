import * as api from '../api/apiService.js';
import { showResult } from '../utils/helpers.js';
import { createElement, createInput, createButton, createSelect, createFormGroup } from '../ui/domElements.js';

export function createDecryptionTab() {
    const card = createElement('div', { className: 'card' });
    const title = createElement('h2', { textContent: 'Dekriptovanje Fajla' });

    const algorithmSelect = createSelect({
        id: 'decAlgorithm',
        options: [
            { value: 'A5/1', text: 'A5/1' },
            { value: 'XTEA', text: 'XTEA' },
            { value: 'OFB', text: 'OFB' }
        ]
    });

    const keyInput = createInput({ id: 'decKey', placeholder: 'Unesite ključ (Base64 ili tekst)' });
    const fileInput = createInput({ id: 'decFile', type: 'file' });
    const resultDiv = createElement('div', { id: 'decResult', className: 'result' });

    const decryptBtn = createButton({
        text: 'Dekriptuj i Preuzmi',
        className: 'btn-primary',
        onClick: async () => {
            if (!keyInput.value || !fileInput.files[0]) {
                showResult(resultDiv, 'Molimo unesite ključ i izaberite fajl', 'error');
                return;
            }

            try {
                showResult(resultDiv, 'Dekriptovanje u toku...', 'info');

                const requiredSize = algorithmSelect.value === 'A5/1' ? 8 : 16;
                const finalKey = keyInput.value;
                const formData = new FormData();
                formData.append('file', fileInput.files[0]);
                formData.append('algorithm', algorithmSelect.value);
                formData.append('key', finalKey); 

                const { blob, filename } = await api.decryptFile(formData);
                
                const url = window.URL.createObjectURL(blob);
                const a = createElement('a');
                a.href = url;
                a.download = filename;
                a.click();
                window.URL.revokeObjectURL(url);

                showResult(resultDiv, 'Fajl uspešno dekriptovan i preuzet!', 'success');
            } catch (error) {
                showResult(resultDiv, error.message, 'error');
            }
        }
    });

    card.append(
        title,
        createFormGroup('Izaberite Algoritam:', algorithmSelect),
        createFormGroup('Ključ:', keyInput),
        createFormGroup('Enkriptovan Fajl:', fileInput),
        decryptBtn,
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
        throw new Error(`Ključ za ovaj algoritam mora imati tačno ${requiredBytes} karaktera (trenutno: ${keyBytes.length}).`);
    }
    return btoa(String.fromCharCode(...keyBytes));
};