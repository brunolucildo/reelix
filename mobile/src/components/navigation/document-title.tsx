import Head from 'expo-router/head';

/**
 * Names the browser tab after the screen (`<title>`, WCAG 2.4.2; spec 0024, R5). Only the web
 * renders it; on Android and iOS `Head` renders nothing.
 */
export function DocumentTitle({ title }: { title: string }) {
  return (
    <Head>
      <title>{`${title} | Reelix`}</title>
    </Head>
  );
}
