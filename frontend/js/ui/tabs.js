import { createElement } from './domElements.js';

export function createTabs(tabConfigs, parentContentElement) {
    const tabsContainer = createElement('div', { className: 'tabs' });

    tabConfigs.forEach((config, index) => {
        const button = createElement('button', { className: 'tab-btn', textContent: config.name });
        button.dataset.tabId = config.id;

        const content = createElement('div', { id: config.id, className: 'tab-content' });
        content.appendChild(config.content());

        if (index === 0) {
            button.classList.add('active');
            content.classList.add('active');
        }

        button.addEventListener('click', () => {
            tabsContainer.querySelector('.active')?.classList.remove('active');
            parentContentElement.querySelector('.active')?.classList.remove('active');
            
            button.classList.add('active');
            content.classList.add('active');

            if (config.onActivate) {
                config.onActivate();
            }
        });

        tabsContainer.appendChild(button);
        parentContentElement.appendChild(content);
    });

    return tabsContainer;
}