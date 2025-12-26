let quillEditor = null;
let dotnetReference = null;

export function initializeQuill(element, initialContent) {
    // Ensure Quill is loaded from CDN
    if (typeof Quill === 'undefined') {
        console.error('Quill library not loaded. Make sure Quill is loaded in App.razor');
        return;
    }

    // Create toolbar configuration - only Bold, Italic, Underline
    const toolbarConfig = [
        [{ 'bold': true }, { 'italic': true }, { 'underline': true }]
    ];

    // Initialize Quill editor
    quillEditor = new Quill(element, {
        theme: 'snow',
        placeholder: 'Enter your study content here...',
        modules: {
            toolbar: toolbarConfig
        }
    });

    // Load initial content if provided
    if (initialContent && initialContent.trim()) {
        try {
            // Try parsing as JSON (Delta format) for backward compatibility
            const delta = JSON.parse(initialContent);
            quillEditor.setContents(delta);
        } catch {
            // If not valid JSON, treat as HTML
            quillEditor.root.innerHTML = initialContent;
        }
    }

    // Prevent default form submission on Enter
    quillEditor.root.addEventListener('keydown', function (e) {
        if (e.ctrlKey && e.key === 'Enter') {
            e.preventDefault();
        }
    });
}

export function setupQuillChangeHandler(dotnetRef) {
    dotnetReference = dotnetRef;

    if (!quillEditor) {
        console.error('Quill editor not initialized');
        return;
    }

    // Listen for text-change event
    quillEditor.on('text-change', function (delta, oldDelta, source) {
        if (source === 'user') {
            // Get content as HTML instead of Delta
            const contentHtml = quillEditor.root.innerHTML;
            
            // Invoke .NET method with updated HTML content
            dotnetRef.invokeMethodAsync('OnContentChanged', contentHtml);
        }
    });
}

export function destroyQuill() {
    if (quillEditor) {
        quillEditor = null;
    }
    dotnetReference = null;
}

export function getEditorContent() {
    if (!quillEditor) return '';
    return quillEditor.root.innerHTML;
}

export function setEditorContent(content) {
    if (!quillEditor) return;
    // Set the HTML content directly
    quillEditor.root.innerHTML = content;
}
