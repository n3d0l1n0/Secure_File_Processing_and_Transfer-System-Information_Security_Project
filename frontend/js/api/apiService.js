const API_BASE = 'http://localhost:5235/api';

async function handleResponse(response) {
    if (!response.ok) {
        const error = await response.json().catch(() => ({ error: 'Greška na serveru' }));
        throw new Error(error.error || 'Nepoznata greška');
    }
    return response;
}

export async function generateKey(keySize) {
    const response = await fetch(`${API_BASE}/crypto/generate-key`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ keySize })
    });
    await handleResponse(response);
    return response.json();
}

export async function encryptFile(formData) {
    const response = await fetch(`${API_BASE}/crypto/encrypt`, { method: 'POST', body: formData });
    await handleResponse(response);
    return response.blob();
}

export async function decryptFile(formData) {
    const response = await fetch(`${API_BASE}/crypto/decrypt`, { method: 'POST', body: formData });
    await handleResponse(response);
    const contentDisposition = response.headers.get('Content-Disposition');
    let filename = 'decrypted_file';
    if (contentDisposition) {
        const matches = /filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/.exec(contentDisposition);
        if (matches != null && matches[1]) {
            filename = matches[1].replace(/['"]/g, '');
        }
    }
    const blob = await response.blob();
    return { blob, filename };
}

export async function startFSW(targetDirectory, outputDirectory, algorithm, key) {
    const response = await fetch(`${API_BASE}/filewatcher/start`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ targetDirectory, outputDirectory, algorithm, key })
    });
    await handleResponse(response);
    return response.json();
}

export async function stopFSW() {
    const response = await fetch(`${API_BASE}/filewatcher/stop`, { method: 'POST' });
    await handleResponse(response);
    return response.json();
}

export async function startTcpServer(port, key) {  
    const response = await fetch(`${API_BASE}/tcp/start-server`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ port: parseInt(port), key })  
    });
    await handleResponse(response);
    return response.json();
}

export async function stopTcpServer() {
    const response = await fetch(`${API_BASE}/tcp/stop-server`, { method: 'POST' });
    await handleResponse(response);
    return response.json();
}

export async function sendFile(formData) {
    const response = await fetch(`${API_BASE}/tcp/send`, { method: 'POST', body: formData });
    await handleResponse(response);
    return response.json();
}

export async function getLogs() {
    const response = await fetch(`${API_BASE}/log`);
    await handleResponse(response);
    return response.json();
}

export async function getReceivedFiles() {
    const response = await fetch(`${API_BASE}/tcp/received`);
    await handleResponse(response);
    return response.json();
}

export async function downloadReceivedFile(fileName) {
    const response = await fetch(`${API_BASE}/tcp/received/${encodeURIComponent(fileName)}`);
    await handleResponse(response);
    return response.blob();
}

export async function deleteReceivedFile(fileName) {  
    const response = await fetch(`${API_BASE}/tcp/received/${encodeURIComponent(fileName)}`, {
        method: 'DELETE'
    });
    await handleResponse(response);
    return response.json();
}

export async function clearReceivedFiles() { 
    const response = await fetch(`${API_BASE}/tcp/clear-received`, {
        method: 'POST'
    });
    await handleResponse(response);
    return response.json();
}

export async function readMetadata(formData) {
    const response = await fetch(`${API_BASE}/tcp/read-metadata`, { 
        method: 'POST', 
        body: formData 
    });
    await handleResponse(response);
    return response.json();
}

export async function getReceivedFileMetadata(fileName) {
    const response = await fetch(`${API_BASE}/tcp/received/${encodeURIComponent(fileName)}/metadata`);
    await handleResponse(response);
    return response.json();
}

