import configService from './configService';
import expeditionsService from './expeditions';

type EventHandler = (msg: any) => void;

let ws: WebSocket | null = null;
let handlers: EventHandler[] = [];
let reconnectTimer: any = null;

function getWsUrl(baseUrl: string) {
  try {
    const u = new URL(baseUrl);
    if (u.protocol === 'https:') u.protocol = 'wss:';
    else u.protocol = 'ws:';
    return `${u.origin}`; // server's http origin; ws server uses same origin and port
  } catch (e) {
    return 'ws://localhost:4000';
  }
}

export async function start() {
  const cfg = await configService.loadConfig();
  if (!cfg.useRemote) return;
  const base = cfg.mockServerBaseUrl || 'http://localhost:4000';
  const wsUrl = getWsUrl(base);

  try {
    if (ws) {
      ws.close();
      ws = null;
    }

    // connect to ws at same origin
    ws = new WebSocket(wsUrl.replace(/^http/, 'ws'));

    ws.onopen = () => {
      console.log('remoteEvents: ws connected');
    };

    ws.onmessage = async (ev) => {
      try {
        const parsed = JSON.parse(ev.data as string);
        // dispatch local handlers
        handlers.forEach(h => {
          try { h(parsed); } catch (e) { console.warn('handler error', e); }
        });

        // if expedition_completed, ensure local expedition marked and reward credited
        if (parsed.type === 'expedition_completed' && parsed.data && parsed.data.id) {
          // call completeExpedition to credit reward and update local storage
          await expeditionsService.completeExpedition(parsed.data.id, parsed.data);
        }
      } catch (e) {
        console.warn('remoteEvents parse error', e);
      }
    };

    ws.onclose = (ev) => {
      console.log('remoteEvents: ws closed', ev?.reason);
      // try reconnect
      if (!reconnectTimer) reconnectTimer = setTimeout(() => { reconnectTimer = null; start(); }, 3000);
    };

    ws.onerror = (err) => {
      console.warn('remoteEvents ws error', err);
    };
  } catch (e) {
    console.warn('remoteEvents start failed', e);
  }
}

export function stop() {
  if (ws) {
    try { ws.close(); } catch(e){}
    ws = null;
  }
  if (reconnectTimer) { clearTimeout(reconnectTimer); reconnectTimer = null; }
}

export function subscribe(handler: EventHandler) {
  handlers.push(handler);
  return () => {
    handlers = handlers.filter(h => h !== handler);
  };
}

export default { start, stop, subscribe };

