export function createElement(tag, { id, className, textContent } = {}) {
    const el = document.createElement(tag);
    if (id) el.id = id;
    if (className) el.className = className;
    if (textContent) el.textContent = textContent;
    return el;
}

export function createInput({ id, type = 'text', placeholder = '', value = '' }) {
    const input = createElement('input', { id, className: 'input' });
    input.type = type;
    input.placeholder = placeholder;
    input.value = value;
    return input;
}

export function createButton({ id, text, className, onClick }) {
    const button = createElement('button', { id, textContent: text, className: `btn ${className}` });
    button.addEventListener('click', onClick);
    return button;
}

export function createSelect({ id, options, selectedValue }) {
    const select = createElement('select', { id, className: 'input' });
    options.forEach(opt => {
        const option = createElement('option', { textContent: opt.text });
        option.value = opt.value;
        select.appendChild(option);
    });
    if (selectedValue) select.value = selectedValue;
    return select;
}

export function createFormGroup(label, element, hintText = '') {
    const group = createElement('div', { className: 'form-group' });
    const labelEl = createElement('label', { textContent: label });
    group.appendChild(labelEl);
    group.appendChild(element);

    if (hintText) {
        const hint = createElement('small', { className: 'hint', textContent: hintText });
        group.appendChild(hint);
    }
    return group;
}