import { Route } from 'react-router-dom'
import { Guard } from '../../account/components/accountUi'
import { PromotionDetailPage, PromotionEditPage, PromotionListPage } from './PromotionDefinitionPages'

export const promotionDefinitionRoutes = <>
  <Route path="owner/promotions" element={<Guard owner><PromotionListPage key="owner" view="owner"/></Guard>}/>
  <Route path="owner/promotions/new" element={<Guard owner><PromotionEditPage key="owner-new" view="owner" create/></Guard>}/>
  <Route path="owner/promotions/:promotionId" element={<Guard owner><PromotionDetailPage key="owner-detail" view="owner"/></Guard>}/>
  <Route path="owner/promotions/:promotionId/edit" element={<Guard owner><PromotionEditPage key="owner-edit" view="owner"/></Guard>}/>
  <Route path="admin/promotions" element={<Guard admin><PromotionListPage key="admin" view="admin"/></Guard>}/>
  <Route path="admin/promotions/new" element={<Guard admin><PromotionEditPage key="admin-new" view="admin" create/></Guard>}/>
  <Route path="admin/promotions/:promotionId" element={<Guard admin><PromotionDetailPage key="admin-detail" view="admin"/></Guard>}/>
  <Route path="admin/promotions/:promotionId/edit" element={<Guard admin><PromotionEditPage key="admin-edit" view="admin"/></Guard>}/>
</>
