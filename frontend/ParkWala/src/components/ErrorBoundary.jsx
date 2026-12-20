import React from 'react';
import { ENV } from '../config/env.js';

export default class ErrorBoundary extends React.Component {
  constructor(props) {
    super(props);
    this.state = { hasError: false, error: null };
  }

  static getDerivedStateFromError(error) {
    return { hasError: true, error };
  }

  render() {
    if (this.state.hasError) {
      return (
        <div className="pw-error-box">
          <h2>Something went wrong</h2>
          <p>We hit a display issue and kept your session safe. Try reloading or going back home.</p>
          {!ENV.isProd && this.state.error && (
            <pre className="pw-error-stack">{this.state.error.stack}</pre>
          )}
          <div className="pw-action-row" style={{ marginTop: 16 }}>
            <button type="button" className="pw-btn pw-btn-outline" onClick={() => window.location.reload()}>
              Reload
            </button>
            <a href="/" className="pw-btn pw-btn-primary">
              Back to Home
            </a>
          </div>
        </div>
      );
    }
    return this.props.children;
  }
}