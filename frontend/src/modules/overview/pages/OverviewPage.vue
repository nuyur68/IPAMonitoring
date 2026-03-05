<template>
  <section class="page">
    <header>
      <p class="eyebrow">Platform Blueprint</p>
      <h2>Unified IPAM + Log Analytics Workspace</h2>
      <p class="subtitle">
        Template UI for an operations system inspired by NetBox, Elastic, Splunk, Graylog and Datadog logs.
      </p>
    </header>

    <div class="grid">
      <article>
        <h3>Core Design</h3>
        <p>Backend uses modular monolith boundaries and dedicated worker ingestion pipeline.</p>
      </article>

      <article>
        <h3>IPAM Domain</h3>
        <p>Network segments, utilization, VRF/site/tenant context and extension points for discovery jobs.</p>
      </article>

      <article>
        <h3>Logs Domain</h3>
        <p>Batch ingestion, parsing, severity modeling and fast feed for incident triage dashboards.</p>
      </article>

      <article>
        <h3>Frontend Direction</h3>
        <p>Feature modules, typed API clients, router-level screens and reusable observability components.</p>
      </article>
    </div>
  </section>
</template>

<style scoped>
.page {
  padding: 1.2rem;
}

.eyebrow {
  font-family: var(--font-mono);
  text-transform: uppercase;
  letter-spacing: 0.13rem;
  font-size: 0.72rem;
  color: var(--accent-cyan-soft);
}

h2 {
  margin: 0.3rem 0;
  font-size: clamp(1.8rem, 4vw, 2.4rem);
}

.subtitle {
  margin-top: 0;
  color: var(--text-subtle);
  max-width: 68ch;
}

.grid {
  margin-top: 1.2rem;
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 1rem;
}

article {
  padding: 1rem;
  border-radius: 0.9rem;
  border: 1px solid rgba(255, 255, 255, 0.08);
  background: linear-gradient(160deg, rgba(8, 28, 52, 0.8), rgba(6, 17, 31, 0.75));
}

h3 {
  margin-top: 0;
}

p {
  margin-bottom: 0;
  color: var(--text-subtle);
  line-height: 1.55;
}

@media (max-width: 980px) {
  .grid {
    grid-template-columns: 1fr;
  }
}
</style>
