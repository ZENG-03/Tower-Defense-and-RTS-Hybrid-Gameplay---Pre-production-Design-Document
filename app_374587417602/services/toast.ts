type ToastHandler = (msg: { text: string; duration?: number }) => void;
let handlers: ToastHandler[] = [];

export function subscribe(fn: ToastHandler) {
  handlers.push(fn);
  return () => { handlers = handlers.filter(h => h !== fn); };
}

export function showToast(text: string, duration: number = 3000) {
  handlers.forEach(h => { try { h({ text, duration }); } catch (e) { console.warn('toast handler error', e); } });
}

export default { subscribe, showToast };

