import React, { useEffect, useState } from 'react';
import { api } from '../lib/api.js';
import { LinkCreator } from '../components/home/LinkCreator.jsx';
import { RecentLinks } from '../components/home/RecentLinks.jsx';

export const Home = ({ onViewDashboard }) => {
  const [recent, setRecent] = useState([]);
  const [recentLoading, setRecentLoading] = useState(true);

  const carregarRecentes = async () => {
    try {
      setRecentLoading(true);
      const response = await api.obterLinks(1, 4);
      setRecent(response.itens || []);
    } catch {
      setRecent([]);
    } finally {
      setRecentLoading(false);
    }
  };

  useEffect(() => {
    carregarRecentes();
  }, []);

  return (
    <div className="home-page">
      <LinkCreator onCreated={carregarRecentes} onViewDashboard={onViewDashboard} />
      <RecentLinks items={recent} loading={recentLoading} />
    </div>
  );
};
