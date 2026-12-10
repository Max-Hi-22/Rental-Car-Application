import { Route } from 'react-router-dom'
import { Guard } from '../account/components/accountUi'
import { OwnerStatisticsPage } from './pages/OwnerStatisticsPage'
import { AdminStatisticsPage } from './pages/AdminStatisticsPage'

export const statisticsRoutes = (
    <>
        <Route
            path="owner/statistics"
            element={<OwnerStatisticsPage />}
        />
        <Route
            path="admin/statistics"
            element={
                <Guard admin>
                    <AdminStatisticsPage />
                </Guard>
            }
        />
    </>
)
