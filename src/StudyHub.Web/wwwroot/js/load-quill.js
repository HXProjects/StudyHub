// Load Quill.js and CSS dynamically
(function() {
    // Load Quill CSS
    const link = document.createElement('link');
    link.rel = 'stylesheet';
    link.href = 'https://cdn.quilljs.com/1.3.6/quill.snow.css';
    document.head.appendChild(link);

    // Load Quill JS
    const script = document.createElement('script');
    script.src = 'https://cdn.quilljs.com/1.3.6/quill.js';
    script.onload = function() {
        console.log('Quill.js loaded successfully');
        window.QuillReady = true;
    };
    script.onerror = function() {
        console.error('Failed to load Quill.js');
    };
    document.head.appendChild(script);
})();
